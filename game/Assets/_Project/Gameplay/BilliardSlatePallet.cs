using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class BilliardSlatePallet
    {
        public readonly struct Slate
        {
            public readonly string Id;
            public readonly long MassG;

            public Slate(string id, long massG)
            {
                Id = id;
                MassG = massG;
            }
        }

        public sealed class Pallet
        {
            public IReadOnlyList<Slate> Slates { get; }
            public long GrossG { get; }

            internal Pallet(List<Slate> slates, long grossG)
            {
                Slates = slates.AsReadOnly();
                GrossG = grossG;
            }
        }

        public enum Outcome { Blocked, InvalidData, Infeasible, Packed }

        public readonly struct Result
        {
            public readonly CargoFit.Verdict Fit;
            public readonly Outcome Status;
            public readonly IReadOnlyList<Pallet> Pallets;

            internal Result(CargoFit.Verdict fit, Outcome status, IReadOnlyList<Pallet> pallets = null)
            {
                Fit = fit;
                Status = status;
                Pallets = pallets ?? Array.Empty<Pallet>();
            }
        }

        public static Result Pack(CargoFit.Feature? declared, IReadOnlyList<Slate> slates,
            long grossLimitG, long tareG, long spacerG)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return new Result(fit, Outcome.Blocked);

            if (slates == null || slates.Count == 0 || grossLimitG <= 0 || tareG < 0 || spacerG < 0)
                return new Result(fit, Outcome.InvalidData);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            bool tooHeavy = false;
            foreach (var slate in slates)
            {
                if (string.IsNullOrWhiteSpace(slate.Id) || !ids.Add(slate.Id) || slate.MassG <= 0)
                    return new Result(fit, Outcome.InvalidData);
                if (slate.MassG > grossLimitG - tareG)
                    tooHeavy = true;
            }
            if (tooHeavy)
                return new Result(fit, Outcome.Infeasible);

            var pallets = new List<Pallet>();
            var current = new List<Slate>();
            long grossG = tareG;
            foreach (var slate in slates)
            {
                // Compare against remaining capacity before adding either mass.
                long freeG = grossLimitG - grossG;
                if (current.Count > 0 && (spacerG > freeG || slate.MassG > freeG - spacerG))
                {
                    pallets.Add(new Pallet(current, grossG));
                    current = new List<Slate>();
                    grossG = tareG;
                }

                grossG = checked(grossG + (current.Count == 0 ? 0 : spacerG) + slate.MassG);
                current.Add(slate);
            }
            pallets.Add(new Pallet(current, grossG));
            return new Result(fit, Outcome.Packed, pallets.AsReadOnly());
        }
    }
}
