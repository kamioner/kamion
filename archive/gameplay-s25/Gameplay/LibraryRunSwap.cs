using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class LibraryRunSwap
    {
        public enum Outcome { Blocked, InvalidData, Infeasible, Success }

        public enum FailReason { None, WindowMiss, Capacity }

        // Mass in grams, length in millimetres. WORKING_VALUE examples live in tests.
        public readonly struct Crate
        {
            public readonly string Id;
            public readonly string BranchId;
            public readonly long MassGrams;
            public readonly long LengthMm;

            public Crate(string id, string branchId, long massGrams, long lengthMm)
            {
                Id = id;
                BranchId = branchId;
                MassGrams = massGrams;
                LengthMm = lengthMm;
            }
        }

        // Continuous simulation minutes, window [WindowFrom, WindowTo).
        // Service ending exactly at WindowTo is allowed.
        public readonly struct Stop
        {
            public readonly string Id;
            public readonly string BranchId;
            public readonly long ArrivalMinute;
            public readonly long WindowFrom;
            public readonly long WindowTo;
            public readonly long ServiceMinutes;
            public readonly IReadOnlyList<string> IssueIds;
            public readonly IReadOnlyList<Crate> Collect;

            public Stop(string id, string branchId, long arrivalMinute, long windowFrom,
                long windowTo, long serviceMinutes, IReadOnlyList<string> issueIds,
                IReadOnlyList<Crate> collect)
            {
                Id = id;
                BranchId = branchId;
                ArrivalMinute = arrivalMinute;
                WindowFrom = windowFrom;
                WindowTo = windowTo;
                ServiceMinutes = serviceMinutes;
                IssueIds = issueIds;
                Collect = collect;
            }
        }

        public readonly struct StopRecord
        {
            public readonly string StopId;
            public readonly string BranchId;
            public readonly long ServiceStartMinute;
            public readonly long ServiceEndMinute;
            public readonly long OccupancyAfterIssue;
            public readonly long OccupancyAfterCollect;
            public readonly long MassGramsAfter;
            public readonly IReadOnlyList<string> IssuedIds;
            public readonly IReadOnlyList<string> CollectedIds;

            internal StopRecord(string stopId, string branchId, long serviceStartMinute,
                long serviceEndMinute, long occupancyAfterIssue, long occupancyAfterCollect,
                long massGramsAfter, IReadOnlyList<string> issuedIds,
                IReadOnlyList<string> collectedIds)
            {
                StopId = stopId;
                BranchId = branchId;
                ServiceStartMinute = serviceStartMinute;
                ServiceEndMinute = serviceEndMinute;
                OccupancyAfterIssue = occupancyAfterIssue;
                OccupancyAfterCollect = occupancyAfterCollect;
                MassGramsAfter = massGramsAfter;
                IssuedIds = issuedIds;
                CollectedIds = collectedIds;
            }
        }

        public sealed class Result
        {
            public Outcome Status { get; }
            public FailReason Reason { get; }
            public long StartOccupancy { get; }
            public long PeakOccupancy { get; }
            public long FinalOccupancy { get; }
            public long PeakMassGrams { get; }
            public long FinalMassGrams { get; }
            // -1 denotes departure; null means capacity was never exceeded.
            public int? FirstOverflowStop { get; }
            public int? FirstWindowMissStop { get; }
            public IReadOnlyList<StopRecord> Stops { get; }
            public IReadOnlyList<string> RemainingIds { get; }

            internal Result(Outcome status, FailReason reason, long startOccupancy,
                long peakOccupancy, long finalOccupancy, long peakMassGrams, long finalMassGrams,
                int? firstOverflowStop, int? firstWindowMissStop, List<StopRecord> stops,
                List<string> remainingIds)
            {
                Status = status;
                Reason = reason;
                StartOccupancy = startOccupancy;
                PeakOccupancy = peakOccupancy;
                FinalOccupancy = finalOccupancy;
                PeakMassGrams = peakMassGrams;
                FinalMassGrams = finalMassGrams;
                FirstOverflowStop = firstOverflowStop;
                FirstWindowMissStop = firstWindowMissStop;
                Stops = stops.AsReadOnly();
                RemainingIds = remainingIds.AsReadOnly();
            }
        }

        // CargoFit.Feature.Pallets is checked before any input validation.
        // Unknown or Incompatible returns the verdict without a plan.
        // Invalid identifiers, references, ranges and overflows yield InvalidData.
        // A missed window or occupancy above capacity yields Infeasible with measurements.
        // Input lists are never mutated. Stops keep event order; remaining IDs use ordinal order.
        public static (CargoFit.Verdict Fit, Outcome Status, Result Plan) Evaluate(
            CargoFit.Feature? declared, long capacity, IReadOnlyList<Crate> onboard,
            IReadOnlyList<Stop> stops)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return (fit, Outcome.Blocked, null);

            if (capacity < 0 || onboard == null || stops == null)
                return Invalid(fit);

            var crates = new Dictionary<string, Crate>(StringComparer.Ordinal);
            var aboard = new HashSet<string>(StringComparer.Ordinal);
            long occupancy = 0;
            long mass = 0;
            foreach (Crate crate in onboard)
            {
                if (!TryRegister(crate, crates) || !aboard.Add(crate.Id))
                    return Invalid(fit);
                occupancy++;
                if (!TryAdd(ref mass, crate.MassGrams))
                    return Invalid(fit);
            }

            var stopIds = new HashSet<string>(StringComparer.Ordinal);
            foreach (Stop stop in stops)
            {
                if (!ValidId(stop.Id) || !stopIds.Add(stop.Id) || !ValidId(stop.BranchId) ||
                    stop.ArrivalMinute < 0 || stop.WindowFrom < 0 || stop.WindowTo <= stop.WindowFrom ||
                    stop.ServiceMinutes < 0 || stop.IssueIds == null || stop.Collect == null)
                    return Invalid(fit);
                long earliestStart = stop.ArrivalMinute < stop.WindowFrom ? stop.WindowFrom : stop.ArrivalMinute;
                if (stop.ServiceMinutes > long.MaxValue - earliestStart)
                    return Invalid(fit);

                var issuedHere = new HashSet<string>(StringComparer.Ordinal);
                foreach (string issueId in stop.IssueIds)
                {
                    if (!ValidId(issueId) || !issuedHere.Add(issueId) ||
                        !crates.TryGetValue(issueId, out Crate issued) ||
                        issued.BranchId != stop.BranchId)
                        return Invalid(fit);
                }

                foreach (Crate crate in stop.Collect)
                {
                    if (!TryRegister(crate, crates) || crate.BranchId != stop.BranchId)
                        return Invalid(fit);
                }
            }

            // Replay occupancy: issue first, then collect, so a full vehicle can swap equal counts.
            aboard = new HashSet<string>(StringComparer.Ordinal);
            occupancy = 0;
            mass = 0;
            foreach (Crate crate in onboard)
            {
                aboard.Add(crate.Id);
                occupancy++;
                mass += crate.MassGrams;
            }

            long startOccupancy = occupancy;
            long peakOccupancy = occupancy;
            long peakMass = mass;
            int? firstOverflow = occupancy > capacity ? -1 : (int?)null;
            int? firstWindowMiss = null;
            var records = new List<StopRecord>(stops.Count);

            for (int i = 0; i < stops.Count; i++)
            {
                Stop stop = stops[i];
                if (!TryServiceWindow(stop, out long serviceStart, out long serviceEnd))
                {
                    firstWindowMiss = i;
                    break;
                }

                var issuedIds = new List<string>(stop.IssueIds.Count);
                foreach (string issueId in stop.IssueIds)
                {
                    if (!aboard.Remove(issueId))
                        return Invalid(fit);
                    occupancy--;
                    mass -= crates[issueId].MassGrams;
                    issuedIds.Add(issueId);
                }

                long afterIssue = occupancy;
                var collectedIds = new List<string>(stop.Collect.Count);
                foreach (Crate crate in stop.Collect)
                {
                    if (!aboard.Add(crate.Id))
                        return Invalid(fit);
                    occupancy++;
                    if (!TryAdd(ref mass, crate.MassGrams))
                        return Invalid(fit);
                    collectedIds.Add(crate.Id);
                }

                if (occupancy > peakOccupancy) peakOccupancy = occupancy;
                if (mass > peakMass) peakMass = mass;
                if (occupancy > capacity && !firstOverflow.HasValue)
                    firstOverflow = i;

                records.Add(new StopRecord(stop.Id, stop.BranchId, serviceStart, serviceEnd,
                    afterIssue, occupancy, mass, issuedIds.AsReadOnly(), collectedIds.AsReadOnly()));
            }

            var remaining = new List<string>(aboard);
            remaining.Sort(StringComparer.Ordinal);

            Outcome status = Outcome.Success;
            FailReason reason = FailReason.None;
            if (firstWindowMiss.HasValue)
            {
                status = Outcome.Infeasible;
                reason = FailReason.WindowMiss;
            }
            else if (firstOverflow.HasValue)
            {
                status = Outcome.Infeasible;
                reason = FailReason.Capacity;
            }

            return (fit, status, new Result(status, reason, startOccupancy, peakOccupancy,
                occupancy, peakMass, mass, firstOverflow, firstWindowMiss, records, remaining));
        }

        private static (CargoFit.Verdict Fit, Outcome Status, Result Plan) Invalid(CargoFit.Verdict fit) =>
            (fit, Outcome.InvalidData, null);

        private static bool TryRegister(Crate crate, Dictionary<string, Crate> crates)
        {
            if (!ValidId(crate.Id) || !ValidId(crate.BranchId) ||
                crate.MassGrams <= 0 || crate.LengthMm <= 0 || crates.ContainsKey(crate.Id))
                return false;
            crates.Add(crate.Id, crate);
            return true;
        }

        private static bool TryServiceWindow(Stop stop, out long serviceStart, out long serviceEnd)
        {
            serviceStart = 0;
            serviceEnd = 0;
            if (stop.ArrivalMinute >= stop.WindowTo)
                return false;
            serviceStart = stop.ArrivalMinute < stop.WindowFrom ? stop.WindowFrom : stop.ArrivalMinute;
            if (serviceStart >= stop.WindowTo)
                return false;
            serviceEnd = serviceStart + stop.ServiceMinutes;
            return serviceEnd <= stop.WindowTo;
        }

        private static bool TryAdd(ref long total, long add)
        {
            if (add > long.MaxValue - total) return false;
            total += add;
            return true;
        }

        private static bool ValidId(string id)
        {
            if (string.IsNullOrWhiteSpace(id) || id != id.Trim())
                return false;
            for (int i = 0; i < id.Length; i++)
                if (char.IsControl(id[i]))
                    return false;
            return true;
        }
    }
}
