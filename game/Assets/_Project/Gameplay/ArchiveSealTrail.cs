using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class ArchiveSealTrail
    {
        public readonly struct Crate
        {
            public readonly string Id, Sent, Received;

            public Crate(string id, string sent, string received)
            {
                Id = id;
                Sent = sent;
                Received = received;
            }
        }

        public readonly struct Replacement
        {
            public readonly string CrateId, OldSeal, NewSeal;

            public Replacement(string crateId, string oldSeal, string newSeal)
            {
                CrateId = crateId;
                OldSeal = oldSeal;
                NewSeal = newSeal;
            }
        }

        public enum Outcome { InvalidData, Matched, WrongOldSeal, ReusedSeal, WrongReceipt }

        public readonly struct Result
        {
            public readonly Outcome Status;
            public readonly string CrateId;
            // Zero-based position in the replacement log, absent for receipt checks.
            public readonly int? ReplacementIndex;

            internal Result(Outcome status, string crateId = null, int? replacementIndex = null)
            {
                Status = status;
                CrateId = crateId;
                ReplacementIndex = replacementIndex;
            }
        }

        private static bool ValidId(string id) =>
            !string.IsNullOrWhiteSpace(id) && id.Trim() == id;

        // Each manifest row pairs dispatch and receipt. Only replacements have event order.
        public static (CargoFit.Verdict Fit, Result? Operation) Check(
            CargoFit.Feature? declared, IReadOnlyList<Crate> crates,
            IReadOnlyList<Replacement> replacements)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return (fit, null);

            var invalid = new Result(Outcome.InvalidData);
            if (crates == null || replacements == null)
                return (fit, invalid);

            var current = new Dictionary<string, string>(StringComparer.Ordinal);
            var used = new HashSet<string>(StringComparer.Ordinal);
            foreach (var crate in crates)
            {
                if (!ValidId(crate.Id) || !ValidId(crate.Sent) || !ValidId(crate.Received) ||
                    !current.TryAdd(crate.Id, crate.Sent) || !used.Add(crate.Sent))
                    return (fit, invalid);
            }

            // Validate the entire log before reporting a discrepancy in a valid shipment.
            foreach (var change in replacements)
            {
                if (!ValidId(change.CrateId) || !current.ContainsKey(change.CrateId) ||
                    !ValidId(change.OldSeal) || !ValidId(change.NewSeal))
                    return (fit, invalid);
            }

            for (int i = 0; i < replacements.Count; i++)
            {
                var change = replacements[i];
                string id = change.CrateId;
                if (current[id] != change.OldSeal)
                    return (fit, new Result(Outcome.WrongOldSeal, id, i));
                if (!used.Add(change.NewSeal))
                    return (fit, new Result(Outcome.ReusedSeal, id, i));
                current[id] = change.NewSeal;
            }

            string first = null;
            foreach (var crate in crates)
            {
                if (current[crate.Id] != crate.Received &&
                    (first == null || string.CompareOrdinal(crate.Id, first) < 0))
                    first = crate.Id;
            }
            return (fit, first == null ? new Result(Outcome.Matched) :
                new Result(Outcome.WrongReceipt, first));
        }
    }
}
