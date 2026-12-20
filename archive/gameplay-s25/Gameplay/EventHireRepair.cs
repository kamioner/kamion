using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    /// <summary>
    /// Assigns damaged event-hire tables, in report order, to the earliest free
    /// station that can handle the fault type. A table with no compatible station
    /// is listed as unassigned and does not block later reports.
    /// Units: continuous integer simulation minutes; repairs occupy [Start, End).
    /// Pure standard-library C# with no other-card dependencies.
    /// </summary>
    public static class EventHireRepair
    {
        public enum Outcome
        {
            Scheduled = 0,
            NoSolution = 1,
            InvalidData = 2
        }

        public enum ValidationError
        {
            None = 0,
            NullInput = 1,
            InvalidFaultType = 2,
            DuplicateFaultTypeId = 3,
            InvalidStation = 4,
            DuplicateStationId = 5,
            UnknownFaultType = 6,
            InvalidReport = 7,
            DuplicateReportId = 8,
            ArithmeticOverflow = 9
        }

        public readonly struct FaultType
        {
            public readonly string Id;
            public readonly long RepairMinutes;

            public FaultType(string id, long repairMinutes)
            {
                Id = id;
                RepairMinutes = repairMinutes;
            }
        }

        public readonly struct Station
        {
            public readonly string Id;
            public readonly long FreeFromMinute;
            public readonly IReadOnlyList<string> FaultTypeIds;

            public Station(string id, long freeFromMinute, IReadOnlyList<string> faultTypeIds)
            {
                Id = id;
                FreeFromMinute = freeFromMinute;
                FaultTypeIds = faultTypeIds;
            }
        }

        public readonly struct Report
        {
            public readonly string Id;
            public readonly string FaultTypeId;
            public readonly long ReportMinute;

            public Report(string id, string faultTypeId, long reportMinute)
            {
                Id = id;
                FaultTypeId = faultTypeId;
                ReportMinute = reportMinute;
            }
        }

        public readonly struct Assignment
        {
            public readonly string TableId;
            public readonly string StationId;
            public readonly string FaultTypeId;
            public readonly long ReportMinute;
            public readonly long StartMinute;
            public readonly long EndMinute;

            internal Assignment(
                string tableId,
                string stationId,
                string faultTypeId,
                long reportMinute,
                long startMinute,
                long endMinute)
            {
                TableId = tableId;
                StationId = stationId;
                FaultTypeId = faultTypeId;
                ReportMinute = reportMinute;
                StartMinute = startMinute;
                EndMinute = endMinute;
            }
        }

        public sealed class Result
        {
            public readonly Outcome Status;
            public readonly ValidationError Error;
            public readonly string ErrorDetail;
            public readonly IReadOnlyList<Assignment> Assignments;
            public readonly IReadOnlyList<string> UnassignedTableIds;
            public readonly IReadOnlyList<Report> Reports;

            private Result(
                Outcome status,
                ValidationError error,
                string errorDetail,
                IReadOnlyList<Assignment> assignments,
                IReadOnlyList<string> unassignedTableIds,
                IReadOnlyList<Report> reports)
            {
                Status = status;
                Error = error;
                ErrorDetail = errorDetail;
                Assignments = assignments;
                UnassignedTableIds = unassignedTableIds;
                Reports = reports;
            }

            internal static Result Scheduled(
                List<Assignment> assignments,
                List<string> unassignedTableIds,
                List<Report> reports)
            {
                return new Result(
                    Outcome.Scheduled,
                    ValidationError.None,
                    null,
                    assignments.AsReadOnly(),
                    unassignedTableIds.AsReadOnly(),
                    reports.AsReadOnly());
            }

            internal static Result NoSolution(string detail, List<Report> reports)
            {
                return new Result(
                    Outcome.NoSolution,
                    ValidationError.None,
                    detail,
                    Array.Empty<Assignment>(),
                    Array.Empty<string>(),
                    reports.AsReadOnly());
            }

            internal static Result Invalid(ValidationError error, string detail)
            {
                return new Result(
                    Outcome.InvalidData,
                    error,
                    detail,
                    Array.Empty<Assignment>(),
                    Array.Empty<string>(),
                    Array.Empty<Report>());
            }
        }

        /// <summary>
        /// Walks reports in input event order. For each table, picks the compatible
        /// station with the earliest start max(ReportMinute, FreeFrom); remaining
        /// ties break by station Id ordinal. Never mutates input collections.
        /// Empty reports are NoSolution. Unmatched tables stay on UnassignedTableIds.
        /// </summary>
        public static Result Assign(
            IReadOnlyList<FaultType> faultTypes,
            IReadOnlyList<Station> stations,
            IReadOnlyList<Report> reports)
        {
            if (faultTypes == null)
                return Result.Invalid(ValidationError.NullInput, "Fault type list is null.");
            if (stations == null)
                return Result.Invalid(ValidationError.NullInput, "Station list is null.");
            if (reports == null)
                return Result.Invalid(ValidationError.NullInput, "Report list is null.");

            var durationByFault = new Dictionary<string, long>(faultTypes.Count, StringComparer.Ordinal);
            for (int i = 0; i < faultTypes.Count; i++)
            {
                FaultType fault = faultTypes[i];
                if (!IsValidId(fault.Id) || fault.RepairMinutes <= 0)
                {
                    return Result.Invalid(
                        ValidationError.InvalidFaultType,
                        "Fault type requires a trimmed ID and RepairMinutes > 0.");
                }

                if (durationByFault.ContainsKey(fault.Id))
                {
                    return Result.Invalid(
                        ValidationError.DuplicateFaultTypeId,
                        "Duplicate fault type ID: " + fault.Id);
                }

                durationByFault.Add(fault.Id, fault.RepairMinutes);
            }

            var stationIds = new HashSet<string>(StringComparer.Ordinal);
            var freeFrom = new Dictionary<string, long>(stations.Count, StringComparer.Ordinal);
            var stationsByFault = new Dictionary<string, List<string>>(StringComparer.Ordinal);
            for (int i = 0; i < stations.Count; i++)
            {
                Station station = stations[i];
                if (!IsValidId(station.Id) || station.FreeFromMinute < 0 || station.FaultTypeIds == null)
                {
                    return Result.Invalid(
                        ValidationError.InvalidStation,
                        "Station requires a trimmed ID, FreeFromMinute >= 0 and a fault-type list.");
                }

                if (!stationIds.Add(station.Id))
                {
                    return Result.Invalid(
                        ValidationError.DuplicateStationId,
                        "Duplicate station ID: " + station.Id);
                }

                var seenFaults = new HashSet<string>(StringComparer.Ordinal);
                for (int f = 0; f < station.FaultTypeIds.Count; f++)
                {
                    string faultId = station.FaultTypeIds[f];
                    if (!IsValidId(faultId))
                    {
                        return Result.Invalid(
                            ValidationError.InvalidStation,
                            "Station fault type ID is blank or untrimmed: " + station.Id);
                    }

                    if (!seenFaults.Add(faultId))
                    {
                        return Result.Invalid(
                            ValidationError.InvalidStation,
                            "Duplicate fault type on station " + station.Id + ": " + faultId);
                    }

                    if (!durationByFault.ContainsKey(faultId))
                    {
                        return Result.Invalid(
                            ValidationError.UnknownFaultType,
                            "Station " + station.Id + " references unknown fault type: " + faultId);
                    }

                    if (!stationsByFault.TryGetValue(faultId, out List<string> ids))
                    {
                        ids = new List<string>();
                        stationsByFault.Add(faultId, ids);
                    }

                    ids.Add(station.Id);
                }

                freeFrom.Add(station.Id, station.FreeFromMinute);
            }

            var copiedReports = new List<Report>(reports.Count);
            var reportIds = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < reports.Count; i++)
            {
                Report report = reports[i];
                if (!IsValidId(report.Id) || !IsValidId(report.FaultTypeId) || report.ReportMinute < 0)
                {
                    return Result.Invalid(
                        ValidationError.InvalidReport,
                        "Report requires trimmed IDs and ReportMinute >= 0.");
                }

                if (!reportIds.Add(report.Id))
                {
                    return Result.Invalid(
                        ValidationError.DuplicateReportId,
                        "Duplicate report ID: " + report.Id);
                }

                if (!durationByFault.ContainsKey(report.FaultTypeId))
                {
                    return Result.Invalid(
                        ValidationError.UnknownFaultType,
                        "Report " + report.Id + " references unknown fault type: " + report.FaultTypeId);
                }

                copiedReports.Add(report);
            }

            if (copiedReports.Count == 0)
            {
                return Result.NoSolution(
                    "No damaged table report is available to schedule.",
                    copiedReports);
            }

            var assignments = new List<Assignment>();
            var unassigned = new List<string>();
            for (int i = 0; i < copiedReports.Count; i++)
            {
                Report report = copiedReports[i];
                if (!stationsByFault.TryGetValue(report.FaultTypeId, out List<string> candidates) ||
                    candidates.Count == 0)
                {
                    // Boundary: no compatible station for this table does not block the next report.
                    unassigned.Add(report.Id);
                    continue;
                }

                string bestId = null;
                long bestStart = 0;
                for (int c = 0; c < candidates.Count; c++)
                {
                    string stationId = candidates[c];
                    long stationFree = freeFrom[stationId];
                    long start = report.ReportMinute > stationFree ? report.ReportMinute : stationFree;
                    if (bestId == null ||
                        start < bestStart ||
                        (start == bestStart && string.CompareOrdinal(stationId, bestId) < 0))
                    {
                        bestId = stationId;
                        bestStart = start;
                    }
                }

                long duration = durationByFault[report.FaultTypeId];
                if (duration > long.MaxValue - bestStart)
                {
                    return Result.Invalid(
                        ValidationError.ArithmeticOverflow,
                        "Repair end minute overflow for table: " + report.Id);
                }

                long end = bestStart + duration;
                assignments.Add(new Assignment(
                    report.Id,
                    bestId,
                    report.FaultTypeId,
                    report.ReportMinute,
                    bestStart,
                    end));
                freeFrom[bestId] = end;
            }

            return Result.Scheduled(assignments, unassigned, copiedReports);
        }

        private static bool IsValidId(string value)
        {
            return !string.IsNullOrWhiteSpace(value) &&
                   string.Equals(value, value.Trim(), StringComparison.Ordinal);
        }
    }
}
