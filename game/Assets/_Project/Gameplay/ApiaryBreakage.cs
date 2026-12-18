using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class ApiaryBreakage
    {
        public readonly struct Carton
        {
            public readonly string Id;
            public readonly int JarCount;

            public Carton(string id, int jarCount)
            {
                Id = id;
                JarCount = jarCount;
            }
        }

        public readonly struct Damage
        {
            public readonly string CartonId;
            public readonly int Position;

            public Damage(string cartonId, int position)
            {
                CartonId = cartonId;
                Position = position;
            }
        }

        public enum Status { Unknown, Incompatible, InvalidData, Counted }

        public readonly struct Result
        {
            public readonly Status Status;
            public readonly int IntactCartons;
            public readonly long SurvivorsInDamagedCartons;

            internal Result(Status status, int intact = 0, long survivors = 0)
            {
                Status = status;
                IntactCartons = intact;
                SurvivorsInDamagedCartons = survivors;
            }
        }

        public static Result Count(CargoFit.Feature? declared, IReadOnlyList<Carton> manifest,
            IReadOnlyList<Damage> reports)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit == CargoFit.Verdict.Incompatible)
                return new Result(Status.Incompatible);
            if (fit != CargoFit.Verdict.Compatible)
                return new Result(Status.Unknown);
            if (manifest == null || reports == null)
                return new Result(Status.InvalidData);

            var sizes = new Dictionary<string, int>(StringComparer.Ordinal);
            foreach (var carton in manifest)
            {
                if (string.IsNullOrWhiteSpace(carton.Id) || carton.JarCount <= 0 ||
                    !sizes.TryAdd(carton.Id, carton.JarCount))
                    return new Result(Status.InvalidData);
            }

            var broken = new Dictionary<string, HashSet<int>>(StringComparer.Ordinal);
            foreach (var report in reports)
            {
                if (string.IsNullOrWhiteSpace(report.CartonId) ||
                    !sizes.TryGetValue(report.CartonId, out int size) ||
                    report.Position < 1 || report.Position > size)
                    return new Result(Status.InvalidData);

                if (!broken.TryGetValue(report.CartonId, out var positions))
                    broken.Add(report.CartonId, positions = new HashSet<int>());
                positions.Add(report.Position);
            }

            // Both the carton count and each size fit in int, so their product fits in long.
            long survivors = 0;
            foreach (var pair in broken)
                survivors += sizes[pair.Key] - pair.Value.Count;
            return new Result(Status.Counted, sizes.Count - broken.Count, survivors);
        }
    }
}
