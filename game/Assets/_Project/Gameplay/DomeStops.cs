using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class DomeStops
    {
        public readonly struct Pallet
        {
            public string Id { get; }
            public string SchoolId { get; }

            public Pallet(string id, string schoolId)
            {
                Id = id;
                SchoolId = schoolId;
            }
        }

        public sealed class Result
        {
            // Null school means every delivery is accessible.
            public string SchoolId { get; }
            public IReadOnlyList<string> BlockingPalletIds { get; }

            internal Result(string schoolId, List<string> blockers)
            {
                SchoolId = schoolId;
                BlockingPalletIds = blockers.AsReadOnly();
            }
        }

        // The route defines all schools. Empty stops are valid.
        public static (CargoFit.Verdict Status, Result Delivery) Check(
            IReadOnlyList<Pallet> fromDoor, IReadOnlyList<string> schools,
            CargoFit.Feature? declared)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (fit.Status, null);

            if (fromDoor == null) throw new ArgumentNullException(nameof(fromDoor));
            if (schools == null) throw new ArgumentNullException(nameof(schools));

            var last = new Dictionary<string, int>(StringComparer.Ordinal);
            foreach (string school in schools)
            {
                if (string.IsNullOrWhiteSpace(school) || last.ContainsKey(school))
                    throw new ArgumentException("Expected unique school IDs.", nameof(schools));
                last.Add(school, -1);
            }

            var ids = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < fromDoor.Count; i++)
            {
                Pallet pallet = fromDoor[i];
                if (string.IsNullOrWhiteSpace(pallet.Id) || !ids.Add(pallet.Id))
                    throw new ArgumentException("Expected unique pallet IDs.", nameof(fromDoor));
                if (pallet.SchoolId == null || !last.ContainsKey(pallet.SchoolId))
                    throw new ArgumentException("Unknown school.", nameof(fromDoor));
                last[pallet.SchoolId] = i;
            }

            // Before the first obstruction, delivered pallets form a contiguous prefix.
            int door = 0;
            var blockers = new List<string>();
            foreach (string school in schools)
            {
                int end = last[school];
                while (door <= end)
                {
                    Pallet pallet = fromDoor[door++];
                    if (pallet.SchoolId != school)
                        blockers.Add(pallet.Id);
                }
                if (blockers.Count != 0)
                    return (fit.Status, new Result(school, blockers));
            }
            return (fit.Status, new Result(null, blockers));
        }
    }
}
