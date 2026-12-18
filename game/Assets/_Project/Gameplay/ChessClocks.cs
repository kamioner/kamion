using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class ChessClocks
    {
        public readonly struct Station
        {
            public readonly string Id;
            public readonly string Mode;
            public readonly long StartMinute;

            public Station(string id, string mode, long startMinute)
            {
                Id = id;
                Mode = mode;
                StartMinute = startMinute;
            }
        }

        public readonly struct Clock
        {
            public readonly string Id;
            public readonly long RemainingMinutes;
            public readonly IReadOnlyList<string> Modes;

            public Clock(string id, long remainingMinutes, params string[] modes)
            {
                Id = id;
                RemainingMinutes = remainingMinutes;
                Modes = modes;
            }
        }

        public readonly struct Assignment
        {
            public readonly string StationId;
            public readonly string ClockId;
            public readonly long? SpareMinutes;

            internal Assignment(string stationId, string clockId, long? spareMinutes)
            {
                StationId = stationId;
                ClockId = clockId;
                SpareMinutes = spareMinutes;
            }
        }

        public sealed class Plan
        {
            public bool Feasible { get; }
            public IReadOnlyList<Assignment> Assignments { get; }

            internal Plan(bool feasible, Assignment[] assignments)
            {
                Feasible = feasible;
                Assignments = Array.AsReadOnly(assignments);
            }
        }

        // Invalid definitions throw. A shortage leaves a row with no clock or spare time.
        public static (CargoFit.Verdict Status, Plan Result) Allocate(
            CargoFit.Feature? declared, long sessionEndMinute,
            IReadOnlyList<Station> stations, IReadOnlyList<Clock> clocks)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (status != CargoFit.Verdict.Compatible) return (status, null);

            if (sessionEndMinute <= 0) throw new ArgumentOutOfRangeException(nameof(sessionEndMinute));
            if (stations == null) throw new ArgumentNullException(nameof(stations));
            if (clocks == null) throw new ArgumentNullException(nameof(clocks));

            var stationIds = new HashSet<string>(StringComparer.Ordinal);
            foreach (var station in stations)
            {
                if (string.IsNullOrWhiteSpace(station.Id) || !stationIds.Add(station.Id) ||
                    string.IsNullOrWhiteSpace(station.Mode))
                    throw new ArgumentException("Missing station ID or mode, or duplicate station.", nameof(stations));
                if (station.StartMinute < 0 || station.StartMinute >= sessionEndMinute)
                    throw new ArgumentOutOfRangeException(nameof(stations));
            }

            var clockIds = new HashSet<string>(StringComparer.Ordinal);
            var modes = new HashSet<string>[clocks.Count];
            for (int i = 0; i < clocks.Count; i++)
            {
                var clock = clocks[i];
                if (string.IsNullOrWhiteSpace(clock.Id) || !clockIds.Add(clock.Id))
                    throw new ArgumentException("Missing or duplicate clock ID.", nameof(clocks));
                if (clock.RemainingMinutes < 0) throw new ArgumentOutOfRangeException(nameof(clocks));
                if (clock.Modes == null || clock.Modes.Count == 0)
                    throw new ArgumentException("Missing clock modes.", nameof(clocks));

                modes[i] = new HashSet<string>(StringComparer.Ordinal);
                foreach (string mode in clock.Modes)
                    if (string.IsNullOrWhiteSpace(mode) || !modes[i].Add(mode))
                        throw new ArgumentException("Missing or duplicate mode.", nameof(clocks));
            }

            var rows = new Assignment[stations.Count];
            var used = new bool[clocks.Count];
            bool feasible = true;
            for (int s = 0; s < stations.Count; s++)
            {
                var station = stations[s];
                // Compare durations directly to avoid adding battery life to an absolute minute.
                long required = checked(sessionEndMinute - station.StartMinute);
                int best = -1;
                for (int i = 0; i < clocks.Count; i++)
                {
                    var clock = clocks[i];
                    if (used[i] || clock.RemainingMinutes < required || !modes[i].Contains(station.Mode))
                        continue;
                    if (best < 0 || clock.RemainingMinutes < clocks[best].RemainingMinutes ||
                        (clock.RemainingMinutes == clocks[best].RemainingMinutes &&
                         string.CompareOrdinal(clock.Id, clocks[best].Id) < 0))
                        best = i;
                }

                if (best < 0)
                {
                    feasible = false;
                    rows[s] = new Assignment(station.Id, null, null);
                    continue;
                }

                used[best] = true;
                var selected = clocks[best];
                rows[s] = new Assignment(station.Id, selected.Id, checked(selected.RemainingMinutes - required));
            }
            return (status, new Plan(feasible, rows));
        }
    }
}
