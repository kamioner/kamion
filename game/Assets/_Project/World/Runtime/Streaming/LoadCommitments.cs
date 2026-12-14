using System;
using System.Collections.Generic;

namespace Game.World.Streaming
{
    /// <summary>Single-threaded byte accounting. The caller supplies the budget and schedules retries.</summary>
    public sealed class LoadCommitments
    {
        // Each read owns a distinct handle, even after retrying the same tile and variant.
        public sealed class Read
        {
            internal readonly (string id, string variant) Key;
            internal readonly long Bytes;
            internal bool Ready;

            internal Read((string id, string variant) key, long bytes)
            {
                Key = key;
                Bytes = bytes;
            }
        }

        readonly Dictionary<(string id, string variant), Read> reads = new Dictionary<(string, string), Read>();

        public long BudgetBytes { get; }
        public long ActiveBytes { get; private set; }
        public long ReservedBytes { get; private set; }
        public long TotalBytes => ActiveBytes + ReservedBytes;

        public LoadCommitments(long budgetBytes)
        {
            if (budgetBytes < 0) throw new ArgumentOutOfRangeException(nameof(budgetBytes));
            BudgetBytes = budgetBytes;
        }

        public bool TryReserve(string id, string variant, long bytes, out Read read)
        {
            if (string.IsNullOrWhiteSpace(id)) throw new ArgumentException(nameof(id));
            if (string.IsNullOrWhiteSpace(variant)) throw new ArgumentException(nameof(variant));
            if (bytes < 0) throw new ArgumentOutOfRangeException(nameof(bytes));

            read = null;
            var key = (id, variant);
            // Subtract before adding so even a long.MaxValue budget cannot wrap.
            if (bytes > BudgetBytes - TotalBytes || reads.ContainsKey(key)) return false;

            read = new Read(key, bytes);
            reads.Add(key, read);
            ReservedBytes += bytes;
            return true;
        }

        bool Current(Read read) =>
            read != null && reads.TryGetValue(read.Key, out var current) && current == read;

        public bool MarkReady(Read read)
        {
            if (!Current(read) || read.Ready) return false;
            ReservedBytes -= read.Bytes;
            ActiveBytes += read.Bytes;
            read.Ready = true;
            return true;
        }

        /// <summary>Release a failed or cancelled read once.</summary>
        public bool Cancel(Read read)
        {
            if (!Current(read) || read.Ready) return false;
            reads.Remove(read.Key);
            ReservedBytes -= read.Bytes;
            return true;
        }

        /// <summary>Keep active bytes charged until unload completes.</summary>
        public bool Unloaded(Read read)
        {
            if (!Current(read) || !read.Ready) return false;
            reads.Remove(read.Key);
            ActiveBytes -= read.Bytes;
            return true;
        }
    }
}
