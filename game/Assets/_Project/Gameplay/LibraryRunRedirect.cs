using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class LibraryRunRedirect
    {
        public enum Outcome { InvalidData, InsufficientLockers, Redirected }

        public readonly struct Assignment
        {
            public readonly string ReservationId;
            public readonly string BranchId;
            public readonly string LockerId;

            public Assignment(string reservationId, string branchId, string lockerId)
            {
                ReservationId = reservationId;
                BranchId = branchId;
                LockerId = lockerId;
            }
        }

        // Locker IDs are local to a branch. Each selected reservation needs one free locker.
        // The returned snapshot retains manifest order. A blocked cargo check has no outcome.
        public static (CargoFit.Verdict Fit, Outcome? Status, IReadOnlyList<Assignment> Assignments)
            Apply(CargoFit.Feature? declared, string closedBranch, string replacement,
                IReadOnlyList<Assignment> manifest, IReadOnlyList<string> selected,
                IReadOnlyList<string> freeLockers)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return (fit, null, null);

            var invalid = (fit, (Outcome?)Outcome.InvalidData, (IReadOnlyList<Assignment>)null);
            if (BadId(closedBranch) || BadId(replacement) || closedBranch == replacement ||
                manifest == null || selected == null || selected.Count == 0 || freeLockers == null)
                return invalid;

            var snapshot = new Assignment[manifest.Count];
            var byId = new Dictionary<string, int>(StringComparer.Ordinal);
            var occupied = new HashSet<(string Branch, string Locker)>();
            for (int i = 0; i < snapshot.Length; i++)
            {
                var item = manifest[i];
                if (BadId(item.ReservationId) || BadId(item.BranchId) || BadId(item.LockerId) ||
                    !byId.TryAdd(item.ReservationId, i) || !occupied.Add((item.BranchId, item.LockerId)))
                    return invalid;
                snapshot[i] = item;
            }

            var requests = new SortedSet<string>(StringComparer.Ordinal);
            foreach (string id in selected)
            {
                if (BadId(id) || !byId.TryGetValue(id, out int index) ||
                    snapshot[index].BranchId != closedBranch || !requests.Add(id))
                    return invalid;
            }

            var lockers = new SortedSet<string>(StringComparer.Ordinal);
            foreach (string id in freeLockers)
            {
                if (BadId(id) || occupied.Contains((replacement, id)) || !lockers.Add(id))
                    return invalid;
            }

            if (requests.Count > lockers.Count)
                return (fit, Outcome.InsufficientLockers, Array.AsReadOnly(snapshot));

            foreach (string id in requests)
            {
                string locker = lockers.Min;
                lockers.Remove(locker);
                snapshot[byId[id]] = new Assignment(id, replacement, locker);
            }
            return (fit, Outcome.Redirected, Array.AsReadOnly(snapshot));
        }

        private static bool BadId(string id) => string.IsNullOrWhiteSpace(id) || id != id.Trim();
    }
}
