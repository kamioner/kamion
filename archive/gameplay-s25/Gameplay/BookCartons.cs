using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class BookCartons
    {
        public readonly struct Carton
        {
            public readonly string Id;
            public readonly int TareG, GrossLimitG, CopyLimit, Stock;

            public Carton(string id, int tareG, int grossLimitG, int copyLimit, int stock)
            {
                Id = id;
                TareG = tareG;
                GrossLimitG = grossLimitG;
                CopyLimit = copyLimit;
                Stock = stock;
            }
        }

        public readonly struct Plan
        {
            public readonly string CartonId;
            public readonly int Count, LastGrossG;
            public readonly long TotalTareG;

            internal Plan(Carton carton, int count, int lastCopies, int copyG)
            {
                CartonId = carton.Id;
                Count = count;
                TotalTareG = (long)count * carton.TareG;
                LastGrossG = checked(carton.TareG + lastCopies * copyG);
            }
        }

        public enum Outcome { InvalidInput, Infeasible, Packed }

        // Only a compatible course has an outcome. Only Packed has a plan.
        public static (CargoFit.Verdict Verdict, Outcome? Status, Plan? Packing) Pack(
            CargoFit.Feature? declared, string editionId, int copies, int copyG,
            IReadOnlyList<Carton> cartons)
        {
            var verdict = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (verdict != CargoFit.Verdict.Compatible)
                return (verdict, null, null);
            if (!ValidId(editionId) || copies <= 0 || copyG <= 0 || cartons == null)
                return (verdict, Outcome.InvalidInput, null);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            Plan? best = null;
            foreach (var carton in cartons)
            {
                if (!ValidId(carton.Id) || !ids.Add(carton.Id) || carton.TareG < 0 ||
                    carton.GrossLimitG <= 0 || carton.CopyLimit <= 0 || carton.Stock < 0)
                    return (verdict, Outcome.InvalidInput, null);

                int capacity = Math.Min(carton.CopyLimit, (carton.GrossLimitG - carton.TareG) / copyG);
                if (capacity <= 0) continue;

                // Leave one copy for the last carton, even for an exact multiple.
                int full = (copies - 1) / capacity;
                if (full >= carton.Stock) continue;
                int lastCopies = copies - full * capacity;
                var candidate = new Plan(carton, full + 1, lastCopies, copyG);
                if (!best.HasValue || Better(candidate, best.Value))
                    best = candidate;
            }
            return (verdict, best.HasValue ? Outcome.Packed : Outcome.Infeasible, best);
        }

        static bool ValidId(string id) => !string.IsNullOrWhiteSpace(id) && id == id.Trim();

        static bool Better(Plan candidate, Plan current)
        {
            if (candidate.Count != current.Count) return candidate.Count < current.Count;
            if (candidate.TotalTareG != current.TotalTareG) return candidate.TotalTareG < current.TotalTareG;
            return string.CompareOrdinal(candidate.CartonId, current.CartonId) < 0;
        }
    }
}
