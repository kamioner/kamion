using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    /// <summary>One batch contains rims and tubes for a single wheel size.</summary>
    public static class VeloPartsTubes
    {
        public readonly struct Rim
        {
            public readonly string Id, ValveType;
            public readonly int MinimumMm;

            public Rim(string id, string valveType, int minimumMm)
            {
                Id = id;
                ValveType = valveType;
                MinimumMm = minimumMm;
            }
        }

        public readonly struct Tube
        {
            public readonly string Id, ValveType;
            public readonly int LengthMm;

            public Tube(string id, string valveType, int lengthMm)
            {
                Id = id;
                ValveType = valveType;
                LengthMm = lengthMm;
            }
        }

        public sealed class Plan
        {
            public IReadOnlyList<(string RimId, string TubeId)> Matches { get; }
            public IReadOnlyList<string> UnservedRimIds { get; }

            internal Plan(List<(string, string)> matches, List<string> unserved)
            {
                Matches = matches.AsReadOnly();
                UnservedRimIds = unserved.AsReadOnly();
            }
        }

        // Invalid definitions throw. A shortage is a valid, possibly empty allocation.
        public static (CargoFit.Verdict Status, Plan Result) Allocate(
            CargoFit.Feature? declared, IReadOnlyList<Rim> rims, IReadOnlyList<Tube> tubes)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (fit.Status, null);

            if (rims == null) throw new ArgumentNullException(nameof(rims));
            if (tubes == null) throw new ArgumentNullException(nameof(tubes));

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var requests = new List<Rim>();
            foreach (var rim in rims)
            {
                Validate(rim.Id, rim.ValveType, rim.MinimumMm, ids, nameof(rims));
                requests.Add(rim);
            }
            ids.Clear();
            var stock = new List<Tube>();
            foreach (var tube in tubes)
            {
                Validate(tube.Id, tube.ValveType, tube.LengthMm, ids, nameof(tubes));
                stock.Add(tube);
            }

            requests.Sort((a, b) => a.MinimumMm != b.MinimumMm
                ? b.MinimumMm.CompareTo(a.MinimumMm) : string.CompareOrdinal(a.Id, b.Id));
            stock.Sort((a, b) => a.LengthMm != b.LengthMm
                ? b.LengthMm.CompareTo(a.LengthMm) : string.CompareOrdinal(b.Id, a.Id));

            var matches = new List<(string, string)>();
            var unserved = new List<string>();
            var available = new Dictionary<string, Stack<Tube>>(StringComparer.Ordinal);
            int next = 0;
            foreach (var rim in requests)
            {
                // Minima only decrease. Push longer tubes and larger tied IDs first
                // so the top is always the shortest eligible tube with the lowest ID.
                while (next < stock.Count && stock[next].LengthMm >= rim.MinimumMm)
                {
                    var tube = stock[next++];
                    if (!available.TryGetValue(tube.ValveType, out var stack))
                        available.Add(tube.ValveType, stack = new Stack<Tube>());
                    stack.Push(tube);
                }

                if (available.TryGetValue(rim.ValveType, out var candidates) && candidates.Count > 0)
                    matches.Add((rim.Id, candidates.Pop().Id));
                else
                    unserved.Add(rim.Id);
            }
            return (fit.Status, new Plan(matches, unserved));
        }

        static void Validate(string id, string type, int mm, HashSet<string> ids, string parameter)
        {
            if (string.IsNullOrWhiteSpace(id) || id != id.Trim() || !ids.Add(id))
                throw new ArgumentException("Invalid or duplicate ID.", parameter);
            if (string.IsNullOrWhiteSpace(type) || type != type.Trim())
                throw new ArgumentException("Invalid valve type.", parameter);
            if (mm <= 0)
                throw new ArgumentOutOfRangeException(parameter, mm, "Length must be positive in mm.");
        }
    }
}
