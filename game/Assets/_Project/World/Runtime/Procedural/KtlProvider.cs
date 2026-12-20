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
            ReadAsset library, string librarySha256);

        sealed class Library
        {
            public readonly CancellationTokenSource Stop = new CancellationTokenSource();
            public Task<FileStream> Data;
            public int Users;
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
        readonly int tileLimit;
        readonly long libraryLimit;
        bool disposed, pumping;

        public int LibraryCount => libraries.Count;
        public int ResidentRequests => pending.Count;
        public int References(string sha256) =>
            libraries.TryGetValue(sha256.ToLowerInvariant(), out var lib) ? lib.References : 0;

        public KtlProvider(Schedule schedule, int maxTileBytes, long maxLibraryBytes)
        {
            this.schedule = schedule ?? throw new ArgumentNullException(nameof(schedule));
            if (maxTileBytes <= 0 || maxLibraryBytes <= 0)
                throw new ArgumentOutOfRangeException();
            tileLimit = maxTileBytes;
            libraryLimit = maxLibraryBytes;
        }

        // Borrowed until the build fence completes. Call from worker threads.
        public delegate void ReadAsset(long offset, Memory<byte> destination, CancellationToken token);

        static void ReadAt(FileStream file, long offset, Memory<byte> destination, CancellationToken token)
        {
            lock (file)
            {
                if (offset < 0 || offset > file.Length - destination.Length)
                    throw new ArgumentOutOfRangeException(nameof(offset));
                file.Position = offset;
                while (!destination.IsEmpty)
                {
                    token.ThrowIfCancellationRequested();
                    int n = file.Read(destination.Span.Slice(0, Math.Min(destination.Length, 65536)));
                    if (n == 0) throw new EndOfStreamException();
                    destination = destination.Slice(n);
                }
            }
        }

        static FileStream OpenLibrary(string path, long limit, string hash, CancellationToken token)
        {
            var file = File.OpenRead(path);
            try
            {
                long length = file.Length;
                if (length <= 0 || length > limit) throw new InvalidDataException(path);
                using var sha = SHA256.Create();
                var buffer = new byte[65536];
                while (file.Position < length)
                {
                    token.ThrowIfCancellationRequested();
                    int n = file.Read(buffer, 0, (int)Math.Min(buffer.Length, length - file.Position));
                    if (n == 0) throw new EndOfStreamException(path);
                    sha.TransformBlock(buffer, 0, n, null, 0);
                }
                sha.TransformFinalBlock(Array.Empty<byte>(), 0, 0);
                string actual = BitConverter.ToString(sha.Hash).Replace("-", "");
                if (file.Length != length || !String.Equals(actual, hash, StringComparison.OrdinalIgnoreCase))
                    throw new InvalidDataException("Library SHA256 mismatch: " + path);
                return file;
            }
            catch
            {
                file.Dispose();
                throw;
            }
        }

        void CheckThread()
        {
            if (Thread.CurrentThread.ManagedThreadId != owner)
                throw new InvalidOperationException("Unity main thread required");
            if (disposed) throw new ObjectDisposedException(nameof(KtlProvider));
        }

        public void Load(string id, string tilePath, string libraryPath, string librarySha256,
            string tileLibraryId)
        {
            CheckThread();
            if (string.IsNullOrEmpty(id)) throw new ArgumentException(nameof(id));
            if (librarySha256 == null || librarySha256.Length != 64)
                throw new ArgumentException(nameof(librarySha256));
            // export_batch.library_digest identifies the version, not the archive contents.
            if (tileLibraryId == null || tileLibraryId.Length != 64)
                throw new ArgumentException(nameof(tileLibraryId));
            var expected = new byte[32];
            for (int i = 0; i < expected.Length; i++)
                expected[i] = Convert.ToByte(tileLibraryId.Substring(2 * i, 2), 16);
            string hash = librarySha256.ToLowerInvariant();
            if (!libraries.TryGetValue(hash, out var lib) || lib.Data.IsFaulted || lib.Users == 0)
            {
                lib = new Library();
                var stop = lib.Stop.Token;
                lib.Data = Task.Run(() => OpenLibrary(libraryPath, libraryLimit, hash, stop), stop);
                libraries[hash] = lib;
            }
            var next = new Request { Id = id, Library = lib, Hash = hash };
            var token = next.Cancellation.Token;
            next.Tile = Task.Run(() => KtlReader.ReadTile(tilePath, expected, token, tileLimit), token);
            lib.Users++;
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
            if (--r.Library.Users == 0) r.Library.Stop.Cancel();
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
                if (r.Tile.IsFaulted || r.Tile.IsCanceled) r.Tile.GetAwaiter().GetResult();
                if (r.Library.Data.IsFaulted || r.Library.Data.IsCanceled) r.Library.Data.GetAwaiter().GetResult();
                if (!r.Tile.IsCompleted || !r.Library.Data.IsCompleted) return;
                var file = r.Library.Data.Result;
                r.Build = factory(r.Id, r.Tile.Result,
                    (at, dst, token) => ReadAt(file, at, dst, token), r.Hash)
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
                if (--r.Library.References == 0)
                {
                    if (libraries.TryGetValue(r.Hash, out var cached) && cached == r.Library)
                        libraries.Remove(r.Hash);
                    r.Library.Stop.Dispose();
                    if (r.Library.Data.Status == TaskStatus.RanToCompletion)
                        r.Library.Data.Result.Dispose();
                }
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
