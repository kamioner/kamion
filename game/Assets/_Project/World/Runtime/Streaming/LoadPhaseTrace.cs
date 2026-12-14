using System;
using System.Collections.Generic;

namespace Game.World.Streaming
{
    /// <summary>One chronological trace. Use a fresh ID for each load attempt.
    /// Counter observations describe the whole process, never an individual tile or disk latency.</summary>
    public sealed class LoadPhaseTrace
    {
        public enum CounterTrend { Missing, Flat, Growing, Reset }

        public readonly struct Interval
        {
            public readonly long StartMs, EndMs;
            public readonly CounterTrend ProcessCounter;
            public long DurationMs => EndMs - StartMs;

            internal Interval(long start, long end, CounterTrend trend)
            {
                StartMs = start;
                EndMs = end;
                ProcessCounter = trend;
            }
        }

        public sealed class Operation
        {
            public Interval? LongestPause { get; private set; }
            public long? ActivationStartMs { get; private set; }
            public long ActivationMs => _lastMs - (ActivationStartMs ?? _lastMs);

            long _lastMs, _startMs, _epoch;
            long? _baseline;
            float _progress;
            bool _started, _missing;

            internal void Observe(long ms, float progress, long? bytes, long epoch, bool activating)
            {
                _lastMs = ms;
                if (activating) ActivationStartMs ??= ms;
                if (ActivationStartMs.HasValue) return;

                if (!_started || progress != _progress)
                {
                    _started = true;
                    _progress = progress;
                    _startMs = ms;
                    _baseline = bytes;
                    _epoch = epoch;
                    _missing = !bytes.HasValue;
                    return;
                }

                _missing |= !bytes.HasValue;
                // Keep the earliest maximum on ties. Only confirmed load samples count.
                if (ms - _startMs <= (LongestPause?.DurationMs ?? 0)) return;
                var trend = epoch != _epoch ? CounterTrend.Reset :
                    _missing ? CounterTrend.Missing :
                    bytes > _baseline ? CounterTrend.Growing : CounterTrend.Flat;
                LongestPause = new Interval(_startMs, ms, trend);
            }
        }

        readonly Dictionary<string, Operation> _operations = new Dictionary<string, Operation>(StringComparer.Ordinal);
        long _timeMs, _epoch;
        long? _lastBytes;

        public Operation Sample(string id, long timeMs, float progress, long? processReadBytes, bool activating = false)
        {
            if (string.IsNullOrEmpty(id)) throw new ArgumentException(nameof(id));
            if (timeMs < _timeMs) throw new ArgumentOutOfRangeException(nameof(timeMs));
            if (float.IsNaN(progress) || progress < 0 || progress > 1)
                throw new ArgumentOutOfRangeException(nameof(progress));
            if (processReadBytes < 0) throw new ArgumentOutOfRangeException(nameof(processReadBytes));

            _timeMs = timeMs;
            // Another operation can witness a reset even if this ID misses the drop.
            if (processReadBytes < _lastBytes) _epoch++;
            _lastBytes = processReadBytes ?? _lastBytes;
            if (!_operations.TryGetValue(id, out var operation))
            {
                operation = new Operation();
                _operations.Add(id, operation);
            }
            operation.Observe(timeMs, progress, processReadBytes, _epoch, activating);
            return operation;
        }
    }
}
