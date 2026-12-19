using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    // Evaluates sequential library branch legs from a continuous departure minute.
    // Windows are half-open [OpenMinute, CloseMinute); service ending exactly at CloseMinute is allowed.
    // If service cannot start inside the window or finish by CloseMinute, the branch is skipped without waiting.
    public static class LibraryRunDelay
    {
        public enum StopOutcome { Served, Skipped }

        public enum SkipReason { None, ArrivedAtOrAfterClose, ServiceExceedsWindow }

        public readonly struct Leg
        {
            public readonly string BranchId;
            public readonly double TravelMinutes;
            public readonly double OpenMinute;
            public readonly double CloseMinute;
            public readonly double ServiceMinutes;

            public Leg(string branchId, double travelMinutes, double openMinute,
                double closeMinute, double serviceMinutes)
            {
                BranchId = branchId;
                TravelMinutes = travelMinutes;
                OpenMinute = openMinute;
                CloseMinute = closeMinute;
                ServiceMinutes = serviceMinutes;
            }
        }

        public readonly struct StopRecord
        {
            public readonly string BranchId;
            public readonly double ArrivalMinute;
            public readonly double WaitMinutes;
            public readonly double? ServiceStartMinute;
            public readonly double? ServiceEndMinute;
            public readonly double DepartureMinute;
            public readonly StopOutcome Outcome;
            public readonly SkipReason SkipReason;

            internal StopRecord(string branchId, double arrivalMinute, double waitMinutes,
                double? serviceStartMinute, double? serviceEndMinute, double departureMinute,
                StopOutcome outcome, SkipReason skipReason)
            {
                BranchId = branchId;
                ArrivalMinute = arrivalMinute;
                WaitMinutes = waitMinutes;
                ServiceStartMinute = serviceStartMinute;
                ServiceEndMinute = serviceEndMinute;
                DepartureMinute = departureMinute;
                Outcome = outcome;
                SkipReason = skipReason;
            }
        }

        public sealed class Result
        {
            public double DepartureMinute { get; }
            public double EndMinute { get; }
            public double TotalTravelMinutes { get; }
            public double TotalWaitMinutes { get; }
            public double TotalServiceMinutes { get; }
            public IReadOnlyList<StopRecord> Stops { get; }
            public IReadOnlyList<string> ServedBranchIds { get; }
            public IReadOnlyList<string> SkippedBranchIds { get; }
            public bool AllServed => SkippedBranchIds.Count == 0;

            internal Result(double departureMinute, double endMinute,
                double totalTravelMinutes, double totalWaitMinutes, double totalServiceMinutes,
                List<StopRecord> stops, List<string> servedBranchIds, List<string> skippedBranchIds)
            {
                DepartureMinute = departureMinute;
                EndMinute = endMinute;
                TotalTravelMinutes = totalTravelMinutes;
                TotalWaitMinutes = totalWaitMinutes;
                TotalServiceMinutes = totalServiceMinutes;
                Stops = stops.AsReadOnly();
                ServedBranchIds = servedBranchIds.AsReadOnly();
                SkippedBranchIds = skippedBranchIds.AsReadOnly();
            }
        }

        // Checks CargoFit.Feature.Pallets before any input validation.
        // Unknown or Incompatible returns the verdict with a null plan.
        // Invalid inputs throw ArgumentException/ArgumentNullException/ArgumentOutOfRangeException;
        // floating-point overflow throws OverflowException. Input legs are never mutated.
        public static (CargoFit.Verdict Verdict, Result Plan) Evaluate(
            CargoFit.Feature? declared, double departureMinute, IReadOnlyList<Leg> legs)
        {
            var verdict = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (verdict != CargoFit.Verdict.Compatible)
                return (verdict, null);

            RequireNonNegativeFinite(departureMinute, nameof(departureMinute));
            if (legs == null) throw new ArgumentNullException(nameof(legs));

            var branchIds = new HashSet<string>(StringComparer.Ordinal);
            foreach (Leg leg in legs)
            {
                if (!ValidId(leg.BranchId) || !branchIds.Add(leg.BranchId))
                    throw new ArgumentException("Branch IDs must be nonblank, trimmed, and unique.", nameof(legs));
                RequireNonNegativeFinite(leg.TravelMinutes, nameof(legs));
                RequireNonNegativeFinite(leg.OpenMinute, nameof(legs));
                RequireNonNegativeFinite(leg.CloseMinute, nameof(legs));
                if (leg.CloseMinute <= leg.OpenMinute)
                    throw new ArgumentException("Window CloseMinute must be greater than OpenMinute.", nameof(legs));
                RequireNonNegativeFinite(leg.ServiceMinutes, nameof(legs));
            }

            var stops = new List<StopRecord>(legs.Count);
            var served = new List<string>();
            var skipped = new List<string>();

            double currentTime = departureMinute;
            double totalTravel = 0.0;
            double totalWait = 0.0;
            double totalService = 0.0;

            foreach (Leg leg in legs)
            {
                double arrival = AddFinite(currentTime, leg.TravelMinutes, "arrival at " + leg.BranchId);
                totalTravel = AddFinite(totalTravel, leg.TravelMinutes, "total travel minutes");

                if (arrival >= leg.CloseMinute)
                {
                    stops.Add(new StopRecord(
                        leg.BranchId, arrival, 0.0, null, null, arrival,
                        StopOutcome.Skipped, SkipReason.ArrivedAtOrAfterClose));
                    skipped.Add(leg.BranchId);
                    currentTime = arrival;
                    continue;
                }

                double serviceStart = arrival < leg.OpenMinute ? leg.OpenMinute : arrival;
                double serviceEnd = AddFinite(serviceStart, leg.ServiceMinutes, "service end at " + leg.BranchId);
                if (serviceEnd > leg.CloseMinute)
                {
                    stops.Add(new StopRecord(
                        leg.BranchId, arrival, 0.0, null, null, arrival,
                        StopOutcome.Skipped, SkipReason.ServiceExceedsWindow));
                    skipped.Add(leg.BranchId);
                    currentTime = arrival;
                    continue;
                }

                double wait = arrival < leg.OpenMinute ? leg.OpenMinute - arrival : 0.0;
                totalWait = AddFinite(totalWait, wait, "total wait minutes");
                totalService = AddFinite(totalService, leg.ServiceMinutes, "total service minutes");

                stops.Add(new StopRecord(
                    leg.BranchId, arrival, wait, serviceStart, serviceEnd, serviceEnd,
                    StopOutcome.Served, SkipReason.None));
                served.Add(leg.BranchId);
                currentTime = serviceEnd;
            }

            var result = new Result(
                departureMinute, currentTime, totalTravel, totalWait, totalService,
                stops, served, skipped);
            return (verdict, result);
        }

        private static bool ValidId(string id) =>
            !string.IsNullOrWhiteSpace(id) && id == id.Trim();

        private static bool IsFinite(double value) =>
            !double.IsNaN(value) && !double.IsInfinity(value);

        private static void RequireNonNegativeFinite(double value, string paramName)
        {
            if (!IsFinite(value) || value < 0.0)
                throw new ArgumentOutOfRangeException(paramName, value, "Time value must be finite and nonnegative.");
        }

        private static double AddFinite(double a, double b, string context)
        {
            double sum = a + b;
            if (!IsFinite(sum))
                throw new OverflowException("Time overflow while computing " + context + ".");
            return sum;
        }
    }
}
