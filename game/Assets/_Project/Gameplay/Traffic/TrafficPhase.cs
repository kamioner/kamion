using System.Collections.Generic;
using static Game.Gameplay.Traffic.TrafficPriority;

namespace Game.Gameplay.Traffic
{
    // One junction. Register the same connectors as TrafficConflict at scene creation.
    public sealed class TrafficPhase
    {
        public enum Light { Red, Yellow, Green }

        sealed class Signal
        {
            public Light Current;
            public readonly Sign Fallback;

            public Signal(Sign fallback) => Fallback = fallback;
        }

        readonly Dictionary<TrafficConnector, Signal> signals = new Dictionary<TrafficConnector, Signal>();
        public bool Failed { get; set; }

        public void Register(TrafficConnector path, Sign fallback = Sign.Unknown)
            => signals.Add(path, new Signal(fallback));

        public void Set(TrafficConnector path, Light light) => signals[path].Current = light;

        // Apply before ObserveAtLine and Resolve, only to queue heads outside the junction.
        // Granted vehicles keep their reservations until TrafficConflict.Release clears the tail.
        public void Apply(Approach head, bool canStopSafely = true)
        {
            head.SignalAllows = false;
            head.Control = Sign.Unknown;
            var path = head.Claim.Path;
            if (path == null || !signals.TryGetValue(path, out var signal)) return;

            if (Failed)
            {
                head.Control = signal.Fallback;
                head.SignalAllows = head.Control >= Sign.Equal && head.Control <= Sign.Stop;
                return;
            }

            head.Control = Sign.Equal;
            head.SignalAllows = signal.Current == Light.Green ||
                (signal.Current == Light.Yellow && !canStopSafely);
        }
    }
}
