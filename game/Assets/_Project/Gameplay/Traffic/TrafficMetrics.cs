using System;
using System.Diagnostics;
using System.IO;

namespace Game.Gameplay.Traffic
{
    // One fixed buffer per trial. Call Step for each simulation tick, EndFrame once
    // per rendered frame (including frames with no ticks). Export after the trial.
    public sealed class TrafficMetrics
    {
        public struct Sample
        {
            public int Steps, ActivePeak, Collections;
            public long CpuTicks, AllocatedBytes, Refused, PoolPeakBytes, UnityBytes;
            public double CpuMs => CpuTicks * 1000.0 / Stopwatch.Frequency;
        }

        readonly Sample[] samples;
        readonly Action simulate;
        Sample current;
        int collections;
        public int Seed { get; }
        public bool Enabled { get; }
        public int Count { get; private set; }

        public TrafficMetrics(int seed, bool enabled, int frames, Action simulate)
        {
            if (frames <= 0) throw new ArgumentOutOfRangeException(nameof(frames));
            Seed = seed;
            Enabled = enabled;
            this.simulate = simulate ?? throw new ArgumentNullException(nameof(simulate));
            samples = new Sample[frames];
            collections = GC.CollectionCount(0);
        }

        void EnsureSpace()
        {
            if (Count == samples.Length) throw new InvalidOperationException("Traffic trial complete");
        }

        public void Step()
        {
            EnsureSpace();
            if (!Enabled) return;
            long bytes = GC.GetAllocatedBytesForCurrentThread();
            long start = Stopwatch.GetTimestamp();
            simulate();
            current.CpuTicks += Stopwatch.GetTimestamp() - start;
            current.AllocatedBytes += GC.GetAllocatedBytesForCurrentThread() - bytes;
            current.Steps++;
        }

        // Supply the refusal delta once per tick, from a single authoritative source.
        // Pool includes views. -1 denotes missing measurement, never substitute Unity total.
        public void Observe(int active, long poolBytes, long refusedDelta)
        {
            EnsureSpace();
            if (!Enabled || active < 0 || poolBytes < -1 || refusedDelta < 0)
                throw new ArgumentException("Invalid traffic observation");
            current.ActivePeak = Math.Max(current.ActivePeak, active);
            current.PoolPeakBytes = poolBytes < 0 || current.PoolPeakBytes < 0
                ? -1 : Math.Max(current.PoolPeakBytes, poolBytes);
            current.Refused += refusedDelta;
            observed = true;
        }

        bool observed;

        public Sample EndFrame(long unityBytes)
        {
            EnsureSpace();
            int now = GC.CollectionCount(0);
            current.Collections = now - collections;
            collections = now;
            current.UnityBytes = unityBytes;
            if (Enabled && !observed) current.PoolPeakBytes = -1;
            Sample result = samples[Count++] = current;
            current = default;
            observed = false;
            return result;
        }

        // WORKING_VALUE, docs/design/RUCH-AI.md. Only the AI subset of the gate.
        // Caller still needs both player runs, all PC checks and PNG review.
        public bool WithinAiBudget(bool high)
        {
            if (!Enabled || Count != samples.Length) return false;
            var cpu = new double[Count];
            bool loaded = false;
            for (int i = 0; i < Count; i++)
            {
                Sample s = samples[i];
                if (s.UnityBytes <= 0 || s.PoolPeakBytes < 0 || s.AllocatedBytes != 0 ||
                    s.PoolPeakBytes > (high ? 32 : 16) * 1024 * 1024 ||
                    s.ActivePeak > (high ? 48 : 24)) return false;
                loaded |= s.ActivePeak > 0 && s.PoolPeakBytes > 0 && s.CpuTicks > 0;
                cpu[i] = s.CpuMs;
            }
            Array.Sort(cpu);
            return loaded && cpu[(int)Math.Ceiling(Count * .95) - 1] <= (high ? .8 : 1);
        }

        public void WriteCsv(TextWriter output)
        {
            output.WriteLine("seed,ai,frame,steps,ai_cpu_ms,ai_alloc_bytes,gc0,refused,active_peak,pool_peak_bytes,unity_bytes");
            for (int i = 0; i < Count; i++)
            {
                Sample s = samples[i];
                output.WriteLine(FormattableString.Invariant(
                    $"{Seed},{(Enabled ? 1 : 0)},{i},{s.Steps},{s.CpuMs:R},{s.AllocatedBytes},{s.Collections},{s.Refused},{s.ActivePeak},{s.PoolPeakBytes},{s.UnityBytes}"));
            }
        }
    }
}
