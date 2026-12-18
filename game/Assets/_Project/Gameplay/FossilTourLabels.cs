using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class FossilTourLabels
    {
        public readonly struct Label
        {
            public readonly string StationId;
            public readonly string SpecimenId;
            public readonly int Version;

            public Label(string stationId, string specimenId, int version)
            {
                StationId = stationId;
                SpecimenId = specimenId;
                Version = version;
            }
        }

        public enum Condition { Correct, Empty, Foreign, Outdated, Newer }

        public sealed class Report
        {
            public IReadOnlyList<(string Station, Condition State)> Stations { get; }
            public IReadOnlyList<(string First, string Second)> Swaps { get; }

            internal Report(List<(string, Condition)> stations, List<(string, string)> swaps)
            {
                Stations = stations.AsReadOnly();
                Swaps = swaps.AsReadOnly();
            }
        }

        // Brak skanu oznacza pustą pozycję. Błędne definicje zgłaszamy wyjątkiem.
        public static (CargoFit.Verdict Status, Report Result) Check(
            CargoFit.Feature? declared, IReadOnlyList<Label> plan, IReadOnlyList<Label> scans)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible) return (fit.Status, null);
            if (plan == null) throw new ArgumentNullException(nameof(plan));
            if (scans == null) throw new ArgumentNullException(nameof(scans));

            var stations = new HashSet<string>(StringComparer.Ordinal);
            var home = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (var target in plan)
            {
                Validate(target, nameof(plan));
                if (!stations.Add(target.StationId) || home.ContainsKey(target.SpecimenId))
                    throw new ArgumentException("Powtórzone stanowisko lub okaz.", nameof(plan));
                home.Add(target.SpecimenId, target.StationId);
            }

            var observed = new Dictionary<string, Label>(StringComparer.Ordinal);
            foreach (var scan in scans)
            {
                Validate(scan, nameof(scans));
                if (!stations.Contains(scan.StationId) || observed.ContainsKey(scan.StationId))
                    throw new ArgumentException("Nieznane lub powtórzone stanowisko.", nameof(scans));
                observed.Add(scan.StationId, scan);
            }

            var findings = new List<(string, Condition)>();
            var swaps = new List<(string, string)>();
            foreach (var target in plan)
            {
                string id = target.StationId;
                Condition state;
                if (!observed.TryGetValue(id, out var actual))
                    state = Condition.Empty;
                else if (actual.SpecimenId != target.SpecimenId)
                {
                    state = Condition.Foreign;
                    // Tylko mniejsze ID zapisuje parę i tylko po sprawdzeniu kierunku powrotnego.
                    if (home.TryGetValue(actual.SpecimenId, out var other) &&
                        string.CompareOrdinal(id, other) < 0 &&
                        observed.TryGetValue(other, out var reverse) &&
                        reverse.SpecimenId == target.SpecimenId)
                        swaps.Add((id, other));
                }
                else if (actual.Version < target.Version) state = Condition.Outdated;
                else if (actual.Version > target.Version) state = Condition.Newer;
                else state = Condition.Correct;
                findings.Add((id, state));
            }
            swaps.Sort((x, y) => string.CompareOrdinal(x.Item1, y.Item1));
            return (fit.Status, new Report(findings, swaps));
        }

        private static void Validate(Label label, string parameter)
        {
            if (string.IsNullOrWhiteSpace(label.StationId) || string.IsNullOrWhiteSpace(label.SpecimenId))
                throw new ArgumentException("Brak ID stanowiska lub okazu.", parameter);
            if (label.Version <= 0)
                throw new ArgumentOutOfRangeException(parameter, "Wersja musi być dodatnia.");
        }
    }
}
