using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;
using Unity.Jobs;
using UnityEngine;

namespace TileLab
{
    /// <summary>One instance per streamer. Construct and drive on the Unity main thread.
    /// Pump every frame even after Unload. Dispose drains outstanding work at shutdown.</summary>
    public sealed class KtlProvider : IDisposable
    {
        public interface IBuild : IDisposable
        {
            // Covers every user of the input buffers, including collision jobs.
            JobHandle Fence { get; }
            GameObject CreateInactiveRoot();
            // Dispose releases native buffers and generated assets after root deactivation.
        }

        // Validate tile sections and embedded library hash before scheduling. Inputs are
        // read-only. On failure the factory owns cleanup of any partially scheduled jobs.
        public delegate IBuild Schedule(string id, ReadOnlyMemory<byte> tile,
            ReadOnlyMemory<byte> library, string librarySha256);

        sealed class Library
        {
            public Task<byte[]> Data;
            public int References;
        }

        sealed class Request
        {
            public string Id, Hash;
            public Library Library;
            public CancellationTokenSource Cancellation = new CancellationTokenSource();
            public Task<byte[]> Tile;
            public IBuild Build;
            public GameObject Root;
            public bool Retired, Completed;
        }

        readonly int owner = Thread.CurrentThread.ManagedThreadId;
        readonly Dictionary<string, Library> libraries = new Dictionary<string, Library>();
        readonly Dictionary<string, Request> current = new Dictionary<string, Request>();
        readonly List<Request> pending = new List<Request>();
        readonly Schedule schedule;
        readonly int tileLimit, libraryLimit;
        bool disposed, pumping;

        public int LibraryCount => libraries.Count;
        public int ResidentRequests => pending.Count;
        public int References(string sha256) =>
            libraries.TryGetValue(sha256.ToLowerInvariant(), out var lib) ? lib.References : 0;

        public KtlProvider(Schedule schedule, int maxTileBytes, int maxLibraryBytes)
        {
            this.schedule = schedule ?? throw new ArgumentNullException(nameof(schedule));
            if (maxTileBytes <= 0 || maxLibraryBytes <= 0)
                throw new ArgumentOutOfRangeException();
            tileLimit = maxTileBytes;
            libraryLimit = maxLibraryBytes;
        }

        static Task<byte[]> Read(string path, int limit, CancellationToken token, string hash = null)
        {
            // Keep open, allocation and hashing off the Unity thread too.
            return Task.Run(async () =>
            {
                using var file = new FileStream(path, FileMode.Open, FileAccess.Read,
                    FileShare.Read, 4096, FileOptions.Asynchronous | FileOptions.SequentialScan);
                long size = file.Length;
                if (size <= 0 || size > limit) throw new InvalidDataException(path);
                var bytes = new byte[(int)size];
                for (int offset = 0; offset < bytes.Length;)
                {
                    token.ThrowIfCancellationRequested();
                    int count = await file.ReadAsync(bytes, offset, bytes.Length - offset, token)
                        .ConfigureAwait(false);
                    if (count == 0) throw new EndOfStreamException(path);
                    offset += count;
                }
                if (hash != null)
                {
                    using var sha = SHA256.Create();
                    string actual = BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-", "");
                    if (!String.Equals(actual, hash, StringComparison.OrdinalIgnoreCase))
                        throw new InvalidDataException("Library SHA256 mismatch: " + path);
                }
                return bytes;
            }, token);
        }

        void CheckThread()
        {
            if (Thread.CurrentThread.ManagedThreadId != owner)
                throw new InvalidOperationException("Unity main thread required");
            if (disposed) throw new ObjectDisposedException(nameof(KtlProvider));
        }

        public void Load(string id, string tilePath, string libraryPath, string librarySha256)
        {
            CheckThread();
            if (string.IsNullOrEmpty(id)) throw new ArgumentException(nameof(id));
            if (librarySha256 == null || librarySha256.Length != 64)
                throw new ArgumentException(nameof(librarySha256));
            string hash = librarySha256.ToLowerInvariant();
            if (!libraries.TryGetValue(hash, out var lib) || lib.Data.IsFaulted)
            {
                lib = new Library { Data = Read(libraryPath, libraryLimit, CancellationToken.None, hash) };
                libraries[hash] = lib;
            }
            var next = new Request { Id = id, Library = lib, Hash = hash };
            next.Tile = Read(tilePath, tileLimit, next.Cancellation.Token);
            lib.References++;
            current.TryGetValue(id, out var old);
            current[id] = next;
            pending.Add(next);
            if (old != null) Retire(old);
        }

        public void Unload(string id)
        {
            CheckThread();
            if (!current.TryGetValue(id, out var r)) return;
            current.Remove(id);
            Retire(r);
        }

        static void Retire(Request r)
        {
            r.Retired = true;
            r.Cancellation.Cancel();
            if (r.Root != null) r.Root.SetActive(false);
        }

        public GameObject GetRoot(string id)
        {
            CheckThread();
            return current.TryGetValue(id, out var r) ? r.Root : null;
        }

        static void Advance(Request r, Schedule factory)
        {
            if (r.Root != null) return;
            if (r.Build == null)
            {
                if (!r.Tile.IsCompleted || !r.Library.Data.IsCompleted) return;
                r.Build = factory(r.Id, r.Tile.GetAwaiter().GetResult(),
                    r.Library.Data.GetAwaiter().GetResult(), r.Hash)
                    ?? throw new InvalidOperationException("Missing KTL build");
                r.Tile = null;
            }
            if (r.Retired || !r.Build.Fence.IsCompleted) return;
            r.Build.Fence.Complete();
            r.Completed = true;
            var root = r.Build.CreateInactiveRoot();
            if (root == null) throw new InvalidOperationException("Missing KTL root");
            // Factory callbacks may synchronously replace this generation.
            if (r.Retired)
            {
                UnityEngine.Object.Destroy(root);
                return;
            }
            r.Root = root;
            root.SetActive(true);
        }

        void Release(int index, bool wait)
        {
            var r = pending[index];
            if (!wait && (!(r.Tile?.IsCompleted ?? true) || !r.Library.Data.IsCompleted ||
                (r.Build != null && !r.Completed && !r.Build.Fence.IsCompleted))) return;
            Observe(r.Tile);
            Observe(r.Library.Data);
            if (!r.Completed) r.Build?.Fence.Complete();
            // A failing build disposer must never decrement the reference twice.
            pending.RemoveAt(index);
            if (r.Root != null) UnityEngine.Object.Destroy(r.Root);
            try { r.Build?.Dispose(); }
            finally
            {
                r.Cancellation.Dispose();
                if (--r.Library.References == 0 && libraries.TryGetValue(r.Hash, out var cached)
                    && cached == r.Library)
                    libraries.Remove(r.Hash);
            }
        }

        static void Observe(Task task)
        {
            if (task == null) return;
            try { task.GetAwaiter().GetResult(); }
            catch (Exception) when (task.IsFaulted || task.IsCanceled) { }
        }

        public void Pump(Action<string, Exception> failed)
        {
            CheckThread();
            if (failed == null) throw new ArgumentNullException(nameof(failed));
            if (pumping) throw new InvalidOperationException("Recursive Pump");
            pumping = true;
            try
            {
                for (int i = pending.Count - 1; i >= 0; --i)
                {
                    var r = pending[i];
                    if (!r.Retired)
                    {
                        try { Advance(r, schedule); }
                        catch (Exception e)
                        {
                            if (!r.Retired)
                            {
                                Unload(r.Id);
                                failed(r.Id, e);
                            }
                        }
                    }
                    if (r.Retired) Release(i, false);
                }
            }
            finally { pumping = false; }
        }

        public void Dispose()
        {
            if (disposed) return;
            CheckThread();
            if (pumping) throw new InvalidOperationException("Dispose outside Pump");
            disposed = true;
            current.Clear();
            foreach (var r in pending)
                if (!r.Retired) Retire(r);
            List<Exception> errors = null;
            for (int i = pending.Count - 1; i >= 0; --i)
            {
                try { Release(i, true); }
                catch (Exception e) { (errors ??= new List<Exception>()).Add(e); }
            }
            if (errors != null) throw new AggregateException(errors);
        }
    }
}
