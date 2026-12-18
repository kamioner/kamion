using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class CeramicChips
    {
        public readonly struct Carton
        {
            public readonly string Id;
            public readonly int Pieces;
            public readonly int Capacity;

            public Carton(string id, int pieces, int capacity)
            {
                Id = id;
                Pieces = pieces;
                Capacity = capacity;
            }
        }

        public readonly struct Report
        {
            public readonly string CartonId;
            // Positions are numbered from 1 through the actual piece count.
            public readonly IReadOnlyList<int> Positions;

            public Report(string cartonId, params int[] positions)
            {
                CartonId = cartonId;
                Positions = positions;
            }
        }

        public enum Outcome { NotEvaluated, InvalidData, Counted }

        public static (CargoFit.Verdict Fit, Outcome Status, long DamagedPieces, int IntactFullCartons)
            Count(CargoFit.Feature? declared, IReadOnlyList<Carton> manifest, IReadOnlyList<Report> reports)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return (fit, Outcome.NotEvaluated, 0, 0);

            var invalid = (fit, Outcome.InvalidData, 0L, 0);
            if (manifest == null || reports == null) return invalid;

            var cartons = new Dictionary<string, Carton>(StringComparer.Ordinal);
            int intactFull = 0;
            foreach (var carton in manifest)
            {
                if (string.IsNullOrWhiteSpace(carton.Id) || carton.Pieces <= 0 ||
                    carton.Pieces > carton.Capacity || !cartons.TryAdd(carton.Id, carton))
                    return invalid;
                if (carton.Pieces == carton.Capacity) intactFull++;
            }

            var damage = new Dictionary<string, HashSet<int>>(StringComparer.Ordinal);
            // At most int.MaxValue cartons with int.MaxValue pieces each fit in long.
            long damaged = 0;
            foreach (var report in reports)
            {
                if (string.IsNullOrWhiteSpace(report.CartonId) ||
                    !cartons.TryGetValue(report.CartonId, out var carton) ||
                    report.Positions == null || report.Positions.Count == 0)
                    return invalid;

                if (!damage.TryGetValue(carton.Id, out var seen))
                {
                    seen = new HashSet<int>();
                    damage.Add(carton.Id, seen);
                    if (carton.Pieces == carton.Capacity) intactFull--;
                }

                foreach (int position in report.Positions)
                {
                    if (position < 1 || position > carton.Pieces) return invalid;
                    if (seen.Add(position)) damaged++;
                }
            }

            return (fit, Outcome.Counted, damaged, intactFull);
        }
    }
}
