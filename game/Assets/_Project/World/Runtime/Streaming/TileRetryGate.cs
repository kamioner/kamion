using System;
using System.Collections.Generic;

namespace Game.World.Streaming
{
    /// <summary>One gate per catalogue snapshot. Pair each granted request with exactly one Complete.</summary>
    public sealed class TileRetryGate
    {
        public enum Outcome { Success, TransientReadError, PermanentError, MissingRegion }

        struct Entry
        {
            public bool InFlight;
            public bool Permanent;
            public int Failures;
            public int DelayIndex;
            public double RetryAt;
        }

        readonly Dictionary<string, Entry> m_Entries = new Dictionary<string, Entry>(StringComparer.Ordinal);
        readonly Func<double> m_Now;
        readonly double[] m_Delays;
        readonly int m_MaxAttempts;

        /// <summary>Includes the initial read. Exhaustion lasts until the next catalogue snapshot.</summary>
        public static TileRetryGate WithAttemptLimit(Func<double> clock, int maxAttempts, params double[] delays)
            => new TileRetryGate(maxAttempts, clock, delays);

        TileRetryGate(int maxAttempts, Func<double> clock, double[] delays) : this(clock, delays)
        {
            if (maxAttempts < 1) throw new ArgumentOutOfRangeException(nameof(maxAttempts));
            m_MaxAttempts = maxAttempts;
        }

        /// <summary>Neither a pending read nor a retry delay closes the road.</summary>
        public bool IsUnavailable(string regionId)
        {
            lock (m_Entries)
                return m_Entries.TryGetValue(regionId, out Entry entry) && entry.Permanent;
        }

        /// <summary>Use monotonic seconds. Repeated failures reuse the last configured delay.</summary>
        public TileRetryGate(Func<double> monotonicSeconds, params double[] delaysSeconds)
        {
            m_Now = monotonicSeconds ?? throw new ArgumentNullException(nameof(monotonicSeconds));
            if (delaysSeconds == null || delaysSeconds.Length == 0)
                throw new ArgumentException("Supply at least one delay.", nameof(delaysSeconds));
            m_Delays = (double[])delaysSeconds.Clone();
            foreach (double delay in m_Delays)
                if (!(delay > 0) || double.IsInfinity(delay))
                    throw new ArgumentOutOfRangeException(nameof(delaysSeconds));
        }

        public bool TryBegin(string regionId, bool inCatalogue)
        {
            if (!inCatalogue || string.IsNullOrWhiteSpace(regionId)) return false;
            lock (m_Entries)
            {
                if (m_Entries.TryGetValue(regionId, out Entry entry) &&
                    (entry.InFlight || entry.Permanent || m_Now() < entry.RetryAt))
                    return false;

                entry.InFlight = true;
                m_Entries[regionId] = entry;
                return true;
            }
        }

        public void Complete(string regionId, Outcome outcome)
        {
            lock (m_Entries)
            {
                if (!m_Entries.TryGetValue(regionId, out Entry entry) || !entry.InFlight)
                    throw new InvalidOperationException("No active tile request for " + regionId);

                entry.InFlight = false;
                switch (outcome)
                {
                    case Outcome.Success:
                        m_Entries.Remove(regionId);
                        return;
                    case Outcome.TransientReadError:
                        if (m_MaxAttempts > 0 && ++entry.Failures >= m_MaxAttempts)
                        {
                            entry.Permanent = true;
                            break;
                        }
                        entry.RetryAt = m_Now() + m_Delays[entry.DelayIndex];
                        if (entry.DelayIndex < m_Delays.Length - 1) entry.DelayIndex++;
                        break;
                    case Outcome.PermanentError:
                    case Outcome.MissingRegion:
                        entry.Permanent = true;
                        break;
                    default:
                        throw new ArgumentOutOfRangeException(nameof(outcome));
                }
                m_Entries[regionId] = entry;
            }
        }
    }
}
