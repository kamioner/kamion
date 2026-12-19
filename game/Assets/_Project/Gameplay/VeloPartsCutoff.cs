using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    // B-7209. Each branch is an independent direct trip on the same simulation timeline.
    public static class VeloPartsCutoff
    {
        public readonly struct Repair
        {
            public readonly string Id;
            public readonly long Minutes;

            public Repair(string id, long minutes)
            {
                Id = id;
                Minutes = minutes;
            }
        }

        public sealed class Branch
        {
            public readonly string Id;
            public readonly long HandoverMinute;
            public readonly long DriveMinutes;
            public readonly long UnloadMinutes;
            public readonly IReadOnlyList<Repair> Repairs;

            public Branch(string id, long handoverMinute, long driveMinutes, long unloadMinutes,
                IReadOnlyList<Repair> repairs)
            {
                Id = id;
                HandoverMinute = handoverMinute;
                DriveMinutes = driveMinutes;
                UnloadMinutes = unloadMinutes;
                Repairs = repairs;
            }
        }

        public readonly struct Cutoff
        {
            public readonly string BranchId;
            public readonly long LatestDepartureMinute;
            // Negative slack denotes lateness. A deadline before minute zero is still meaningful.
            public readonly long SlackMinutes;
            public bool CanMakeIt => SlackMinutes >= 0;

            internal Cutoff(string id, long latest, long ready)
            {
                BranchId = id;
                LatestDepartureMinute = latest;
                SlackMinutes = checked(latest - ready);
            }
        }

        // Invalid definitions throw ArgumentException, unrepresentable minutes throw OverflowException.
        public static (CargoFit.Verdict Status, IReadOnlyList<Cutoff> Results) Evaluate(
            CargoFit.Feature? declared, long palletReadyMinute, IReadOnlyList<Branch> branches)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (fit.Status, Array.Empty<Cutoff>());

            if (palletReadyMinute < 0) throw new ArgumentOutOfRangeException(nameof(palletReadyMinute));
            if (branches == null || branches.Count == 0)
                throw new ArgumentException("At least one branch is required.", nameof(branches));

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var results = new List<Cutoff>(branches.Count);
            foreach (var branch in branches)
            {
                if (branch == null || string.IsNullOrWhiteSpace(branch.Id) || !ids.Add(branch.Id))
                    throw new ArgumentException("Missing or duplicate branch ID.", nameof(branches));
                if (branch.HandoverMinute < 0 || branch.DriveMinutes < 0 || branch.UnloadMinutes < 0)
                    throw new ArgumentOutOfRangeException(nameof(branches), "Negative branch time.");
                if (branch.Repairs == null)
                    throw new ArgumentException("Missing repair queue.", nameof(branches));

                var repairIds = new HashSet<string>(StringComparer.Ordinal);
                long latest = branch.HandoverMinute;
                checked
                {
                    foreach (var repair in branch.Repairs)
                    {
                        if (string.IsNullOrWhiteSpace(repair.Id) || !repairIds.Add(repair.Id))
                            throw new ArgumentException("Missing or duplicate repair ID in branch.", nameof(branches));
                        if (repair.Minutes <= 0)
                            throw new ArgumentOutOfRangeException(nameof(branches), "Repair time must be positive.");
                        latest -= repair.Minutes;
                    }
                    latest -= branch.UnloadMinutes;
                    latest -= branch.DriveMinutes;
                }
                results.Add(new Cutoff(branch.Id, latest, palletReadyMinute));
            }

            results.Sort((a, b) =>
            {
                int order = a.LatestDepartureMinute.CompareTo(b.LatestDepartureMinute);
                return order != 0 ? order : string.CompareOrdinal(a.BranchId, b.BranchId);
            });
            return (fit.Status, results.AsReadOnly());
        }
    }
}
