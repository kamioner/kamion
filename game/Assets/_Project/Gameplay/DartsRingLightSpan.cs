using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class DartsRingLightSpan
    {
        public readonly struct Board
        {
            public readonly string Id;
            public readonly int DiameterMm;

            public Board(string id, int diameterMm)
            {
                Id = id;
                DiameterMm = diameterMm;
            }
        }

        public readonly struct Ring
        {
            public readonly string Id;
            public readonly int MinMm;
            public readonly int MaxMm;

            public Ring(string id, int minMm, int maxMm)
            {
                Id = id;
                MinMm = minMm;
                MaxMm = maxMm;
            }
        }

        public sealed class Allocation
        {
            public IReadOnlyList<(string BoardId, string RingId)> Pairs { get; }
            public IReadOnlyList<string> MissingBoardIds { get; }

            internal Allocation(List<(string, string)> pairs, List<string> missing)
            {
                Pairs = pairs.AsReadOnly();
                MissingBoardIds = missing.AsReadOnly();
            }
        }

        public static (CargoFit.Verdict Verdict, Allocation Result) Assign(
            CargoFit.Feature? declared, IReadOnlyList<Board> boards, IReadOnlyList<Ring> rings)
        {
            var verdict = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (verdict != CargoFit.Verdict.Compatible)
                return (verdict, null);

            if (boards == null) throw new ArgumentNullException(nameof(boards));
            if (rings == null) throw new ArgumentNullException(nameof(rings));

            var orderedBoards = new List<Board>(boards);
            var orderedRings = new List<Ring>(rings);
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var board in orderedBoards)
                if (string.IsNullOrWhiteSpace(board.Id) || !ids.Add(board.Id) || board.DiameterMm <= 0)
                    throw new ArgumentException("Expected unique board IDs and positive diameters.", nameof(boards));

            ids.Clear();
            foreach (var ring in orderedRings)
                if (string.IsNullOrWhiteSpace(ring.Id) || !ids.Add(ring.Id) ||
                    ring.MinMm <= 0 || ring.MaxMm < ring.MinMm)
                    throw new ArgumentException("Expected unique ring IDs and positive closed ranges.", nameof(rings));

            orderedBoards.Sort((a, b) => a.DiameterMm == b.DiameterMm
                ? string.CompareOrdinal(a.Id, b.Id) : a.DiameterMm.CompareTo(b.DiameterMm));
            orderedRings.Sort((a, b) => a.MinMm.CompareTo(b.MinMm));
            var available = new SortedSet<Ring>(Comparer<Ring>.Create((a, b) =>
                a.MaxMm == b.MaxMm ? string.CompareOrdinal(a.Id, b.Id) : a.MaxMm.CompareTo(b.MaxMm)));

            var pairs = new List<(string, string)>();
            var missing = new List<string>();
            int next = 0;
            foreach (var board in orderedBoards)
            {
                while (next < orderedRings.Count && orderedRings[next].MinMm <= board.DiameterMm)
                    available.Add(orderedRings[next++]);

                // Later boards cannot use a ring that is already too small.
                while (available.Count > 0 && available.Min.MaxMm < board.DiameterMm)
                    available.Remove(available.Min);

                if (available.Count == 0)
                {
                    missing.Add(board.Id);
                    continue;
                }

                var chosen = available.Min;
                available.Remove(chosen);
                pairs.Add((board.Id, chosen.Id));
            }
            return (verdict, new Allocation(pairs, missing));
        }
    }
}
