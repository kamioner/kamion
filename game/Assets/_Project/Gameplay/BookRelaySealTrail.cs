using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace Game.Gameplay
{
    public static class BookRelaySealTrail
    {
        public readonly struct Crate
        {
            public readonly string Id;
            public readonly string InitialSeal;

            public Crate(string id, string initialSeal)
            {
                Id = id;
                InitialSeal = initialSeal;
            }
        }

        public readonly struct Change
        {
            public readonly string CrateId;
            public readonly string OldSeal;
            public readonly string NewSeal;

            public Change(string crateId, string oldSeal, string newSeal)
            {
                CrateId = crateId;
                OldSeal = oldSeal;
                NewSeal = newSeal;
            }
        }

        public enum Outcome { Complete, InvalidData, OldSealMismatch, SealReused }

        public sealed class Result
        {
            public Outcome Status { get; }
            // Zero-based index in the caller's sequence. Definition errors have no event.
            public int? ErrorIndex { get; }
            // Initial seals and accepted prefix only, ordered by crate ID.
            public IReadOnlyDictionary<string, IReadOnlyList<string>> Trails { get; }

            internal Result(Outcome status, int? index, Dictionary<string, List<string>> trails)
            {
                Status = status;
                ErrorIndex = index;
                var snapshot = new SortedDictionary<string, IReadOnlyList<string>>(StringComparer.Ordinal);
                if (trails != null)
                    foreach (var pair in trails)
                        snapshot.Add(pair.Key, pair.Value.AsReadOnly());
                Trails = new ReadOnlyDictionary<string, IReadOnlyList<string>>(snapshot);
            }
        }

        private static bool ValidId(string id) =>
            !string.IsNullOrWhiteSpace(id) && id == id.Trim();

        public static (CargoFit.Verdict Verdict, Result Operation) Replay(
            CargoFit.Feature? declared, IReadOnlyList<Crate> crates, IReadOnlyList<Change> changes)
        {
            var verdict = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (verdict != CargoFit.Verdict.Compatible)
                return (verdict, null);

            if (crates == null || crates.Count <= 0 || changes == null || changes.Count < 0)
                return (verdict, new Result(Outcome.InvalidData, null, null));

            var trails = new Dictionary<string, List<string>>(StringComparer.Ordinal);
            var used = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < crates.Count; i++)
            {
                var crate = crates[i];
                if (!ValidId(crate.Id) || !ValidId(crate.InitialSeal) ||
                    trails.ContainsKey(crate.Id) || !used.Add(crate.InitialSeal))
                    return (verdict, new Result(Outcome.InvalidData, null, null));

                trails.Add(crate.Id, new List<string> { crate.InitialSeal });
            }

            // Never release a number, even after its seal has been removed.
            for (int i = 0; i < changes.Count; i++)
            {
                var change = changes[i];
                if (!ValidId(change.CrateId) || !ValidId(change.OldSeal) ||
                    !ValidId(change.NewSeal) || !trails.TryGetValue(change.CrateId, out var trail))
                    return (verdict, new Result(Outcome.InvalidData, i, trails));

                if (trail[trail.Count - 1] != change.OldSeal)
                    return (verdict, new Result(Outcome.OldSealMismatch, i, trails));

                if (trail.Count == int.MaxValue || used.Count == int.MaxValue)
                    return (verdict, new Result(Outcome.InvalidData, i, trails));
                if (!used.Add(change.NewSeal))
                    return (verdict, new Result(Outcome.SealReused, i, trails));

                trail.Add(change.NewSeal);
            }
            return (verdict, new Result(Outcome.Complete, null, trails));
        }
    }
}
