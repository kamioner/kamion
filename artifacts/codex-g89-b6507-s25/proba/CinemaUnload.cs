using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class CinemaUnload
    {
        public readonly struct Result
        {
            public CargoFit.Verdict Status { get; }
            // Null unless compatible. An empty list means unobstructed access.
            public IReadOnlyList<string> Blockers { get; }

            internal Result(CargoFit.Verdict status, IReadOnlyList<string> blockers)
            {
                Status = status;
                Blockers = blockers;
            }
        }

        // Rows contain pallet references from the doors inward. A wide pallet
        // may occur in multiple rows, but only once in each row.
        public static Result Check(CargoFit.Feature? declared,
            IReadOnlyList<IReadOnlyList<string>> rows, IReadOnlyList<string> unloadHere)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (status != CargoFit.Verdict.Compatible)
                return new Result(status, null);

            if (rows == null) throw new ArgumentNullException(nameof(rows));
            if (unloadHere == null) throw new ArgumentNullException(nameof(unloadHere));

            var targets = new HashSet<string>(StringComparer.Ordinal);
            foreach (string id in unloadHere)
                AddUnique(targets, id, nameof(unloadHere));

            var missing = new HashSet<string>(targets, StringComparer.Ordinal);
            var blockers = new SortedSet<string>(StringComparer.Ordinal);
            foreach (var row in rows)
            {
                if (row == null) throw new ArgumentException("Null row.", nameof(rows));
                var seen = new HashSet<string>(StringComparer.Ordinal);
                bool targetBeyond = false;
                for (int i = row.Count - 1; i >= 0; --i)
                {
                    string id = row[i];
                    AddUnique(seen, id, nameof(rows));
                    if (targets.Contains(id))
                    {
                        targetBeyond = true;
                        missing.Remove(id);
                    }
                    else if (targetBeyond)
                        blockers.Add(id);
                }
            }

            if (missing.Count != 0)
                throw new ArgumentException("Unloaded pallet absent from rows.", nameof(unloadHere));

            return new Result(status, new List<string>(blockers).AsReadOnly());
        }

        private static void AddUnique(HashSet<string> ids, string id, string parameter)
        {
            if (string.IsNullOrWhiteSpace(id) || id != id.Trim() || !ids.Add(id))
                throw new ArgumentException("Invalid or duplicate pallet ID.", parameter);
        }
    }
}
