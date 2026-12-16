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
            ValidateAndTrack(timeMs, progress, processReadBytes);
            if (!_operations.TryGetValue(id, out var operation))
            {
                operation = new Operation();
                _operations.Add(id, operation);
            }
            operation.Observe(timeMs, progress, processReadBytes, _epoch, activating);
            return operation;
        }

        void ValidateAndTrack(long timeMs, float progress, long? processReadBytes)
        {
            if (timeMs < _timeMs) throw new ArgumentOutOfRangeException(nameof(timeMs));
            if (float.IsNaN(progress) || progress < 0 || progress > 1)
                throw new ArgumentOutOfRangeException(nameof(progress));
            if (processReadBytes < 0) throw new ArgumentOutOfRangeException(nameof(processReadBytes));

            _timeMs = timeMs;
            // Another operation can witness a reset even if this ID misses the drop.
            if (processReadBytes < _lastBytes) _epoch++;
            _lastBytes = processReadBytes ?? _lastBytes;
        }

        public enum Outcome { Loading, Cancelled, Failed, Ready }

        // A tile holds only its current attempt. Completed visits never accumulate in _operations.
        public sealed class Attempt
        {
            readonly LoadPhaseTrace trace;
            public readonly long Id, Trip;
            public readonly int Visit;
            public readonly string Target, Tier, Direction;
            public readonly Operation Phases = new Operation();
            public Outcome State { get; private set; }
            public float? ReadyDistanceM { get; private set; }
            public long StartMs { get; }
            public long? EndMs { get; private set; }

            internal Attempt(LoadPhaseTrace trace, long id, long trip, int visit, string target, string tier, long ms, string direction)
            {
                this.trace = trace;
                Id = id;
                Trip = trip;
                Visit = visit;
                Target = target;
                Tier = tier;
                Direction = direction;
                StartMs = ms;
            }

            public void Sample(long ms, float progress, long? processReadBytes = null, bool activating = false)
            {
                if (State != Outcome.Loading) return;
                trace.ValidateAndTrack(ms, progress, processReadBytes);
                Phases.Observe(ms, progress, processReadBytes, trace._epoch, activating);
            }

            public void Finish(long ms, Outcome outcome, float? distanceM = null)
            {
                if (State != Outcome.Loading) return;
                if (outcome == Outcome.Loading || (outcome == Outcome.Ready) != distanceM.HasValue)
                    throw new ArgumentException(nameof(outcome));
                trace.ValidateAndTrack(ms, 1, null);
                if (Phases.ActivationStartMs.HasValue)
                    Phases.Observe(ms, 1, null, trace._epoch, true);
                State = outcome;
                ReadyDistanceM = distanceM;
                EndMs = ms;
                if (outcome == Outcome.Ready && Phases.ActivationStartMs is long activation &&
                    !string.IsNullOrWhiteSpace(Direction) && !string.IsNullOrWhiteSpace(Target) &&
                    !string.IsNullOrWhiteSpace(Tier))
                    trace.latest[(Direction, Target, Tier)] = (activation - StartMs, ms - activation);
            }

            public override string ToString()
            {
                var pause = Phases.LongestPause;
                return FormattableString.Invariant($"[P1] trip={Trip} visit={Visit} op={Id} target={Target} tier={Tier} status={State} startMs={StartMs} endMs={EndMs} pauseMs={pause?.DurationMs.ToString() ?? "unknown"} processIO={pause?.ProcessCounter ?? CounterTrend.Missing} activationMs={(Phases.ActivationStartMs.HasValue ? Phases.ActivationMs.ToString() : "unknown")} readyDistanceM={ReadyDistanceM?.ToString("R", System.Globalization.CultureInfo.InvariantCulture) ?? "unknown"}");
            }
        }

        // Keep one complete pair per directed branch and tier across visits.
        readonly Dictionary<(string direction, string target, string tier), (long load, long activation)> latest =
            new Dictionary<(string, string, string), (long, long)>();

        internal bool TryGetTiming(string direction, string target, string tier,
            out (long load, long activation) timing) =>
            latest.TryGetValue((direction, target, tier), out timing);

        long nextId;

        public Attempt Begin(long trip, int visit, string target, string tier, long ms) =>
            Begin(trip, visit, target, tier, ms, null);

        public Attempt Begin(long trip, int visit, string target, string tier, long ms, string direction)
        {
            ValidateAndTrack(ms, 0, null);
            return new Attempt(this, ++nextId, trip, visit, target, tier, ms, direction);
        }
    }
}
