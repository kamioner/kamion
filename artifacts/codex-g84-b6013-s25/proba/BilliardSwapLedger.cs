using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class BilliardSwapLedger
    {
        public readonly struct Spec
        {
            public readonly string Model;
            public readonly string Index;
            public readonly int ThicknessMm;

            public Spec(string model, string index, int thicknessMm)
            {
                Model = model;
                Index = index;
                ThicknessMm = thicknessMm;
            }
        }

        public readonly struct Claim
        {
            public readonly string Id;
            public readonly Spec Required;

            public Claim(string id, Spec required)
            {
                Id = id;
                Required = required;
            }
        }

        public readonly struct Plate
        {
            public readonly string Id;
            public readonly Spec Specification;
            public readonly bool IsFree;

            public Plate(string id, Spec specification, bool isFree)
            {
                Id = id;
                Specification = specification;
                IsFree = isFree;
            }
        }

        public static (CargoFit.Verdict Verdict,
            IReadOnlyList<(string ClaimId, string PlateId)> Assignments,
            IReadOnlyList<string> Waiting) Allocate(
            CargoFit.Feature? declared, IReadOnlyList<Claim> claims, IReadOnlyList<Plate> plates)
        {
            var verdict = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (verdict != CargoFit.Verdict.Compatible)
                return (verdict, Array.Empty<(string, string)>(), Array.Empty<string>());

            if (claims == null) throw new ArgumentNullException(nameof(claims));
            if (plates == null) throw new ArgumentNullException(nameof(plates));

            var stock = new Dictionary<(string, string, int), SortedSet<string>>();
            var plateIds = new HashSet<string>(StringComparer.Ordinal);
            foreach (var plate in plates)
            {
                var key = Validate(plate.Id, plate.Specification, plateIds, nameof(plates));
                if (!plate.IsFree) continue;
                if (!stock.TryGetValue(key, out var ids))
                {
                    ids = new SortedSet<string>(StringComparer.Ordinal);
                    stock.Add(key, ids);
                }
                ids.Add(plate.Id);
            }

            var assignments = new List<(string, string)>();
            var waiting = new List<string>();
            var claimIds = new HashSet<string>(StringComparer.Ordinal);
            foreach (var claim in claims)
            {
                var key = Validate(claim.Id, claim.Required, claimIds, nameof(claims));
                if (!stock.TryGetValue(key, out var ids) || ids.Count == 0)
                {
                    waiting.Add(claim.Id);
                    continue;
                }

                string chosen = ids.Min;
                ids.Remove(chosen);
                assignments.Add((claim.Id, chosen));
            }
            return (verdict, assignments.AsReadOnly(), waiting.AsReadOnly());
        }

        private static (string, string, int) Validate(string id, Spec spec,
            HashSet<string> seen, string parameter)
        {
            if (string.IsNullOrWhiteSpace(id) || !seen.Add(id))
                throw new ArgumentException("Puste lub powtórzone ID.", parameter);
            if (string.IsNullOrWhiteSpace(spec.Model) || string.IsNullOrWhiteSpace(spec.Index))
                throw new ArgumentException("Brak modelu lub indeksu.", parameter);
            if (spec.ThicknessMm <= 0)
                throw new ArgumentOutOfRangeException(parameter, "Grubość musi być dodatnia.");
            return (spec.Model, spec.Index, spec.ThicknessMm);
        }
    }
}
