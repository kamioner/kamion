using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class PotteryRunRelease
    {
        public readonly struct Batch
        {
            public readonly string Id;
            public readonly long SessionEndMinute;
            public readonly long WaitMinutes;
            public readonly long? ApprovedMinute;

            public Batch(string id, long sessionEndMinute, long waitMinutes, long? approvedMinute)
            {
                Id = id;
                SessionEndMinute = sessionEndMinute;
                WaitMinutes = waitMinutes;
                ApprovedMinute = approvedMinute;
            }
        }

        public enum Status { CargoBlocked, InvalidData, AwaitingApproval, Ready }

        // Approval can arrive during the wait. Both conditions must hold at pickup.
        public static (CargoFit.Verdict Fit, Status State, long? PickupMinute,
            IReadOnlyList<string> MissingApprovals) Evaluate(
                CargoFit.Feature? declared, IReadOnlyList<Batch> rack)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return (fit, Status.CargoBlocked, null, null);

            if (rack == null || rack.Count == 0)
                return (fit, Status.InvalidData, null, null);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var missing = new List<string>();
            long pickup = 0;
            foreach (var batch in rack)
            {
                long end = batch.SessionEndMinute;
                if (string.IsNullOrWhiteSpace(batch.Id) || !ids.Add(batch.Id) ||
                    end < 0 || batch.WaitMinutes < 0 || batch.WaitMinutes > long.MaxValue - end ||
                    batch.ApprovedMinute < end)
                    return (fit, Status.InvalidData, null, null);

                if (!batch.ApprovedMinute.HasValue)
                {
                    missing.Add(batch.Id);
                    continue;
                }

                long ready = Math.Max(end + batch.WaitMinutes, batch.ApprovedMinute.Value);
                pickup = Math.Max(pickup, ready);
            }

            if (missing.Count == 0)
                return (fit, Status.Ready, pickup, Array.Empty<string>());

            missing.Sort(StringComparer.Ordinal);
            return (fit, Status.AwaitingApproval, null, missing.AsReadOnly());
        }
    }
}
