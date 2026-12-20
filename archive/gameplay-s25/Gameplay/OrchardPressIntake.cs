using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Gameplay
{
    public static class OrchardPressIntake
    {
        public enum Status { Unknown, Incompatible, InvalidData, Scheduled }

        public readonly struct Tipper
        {
            public readonly string Id, CrateType;
            public readonly int FreeFromMinute;

            public Tipper(string id, string crateType, int freeFromMinute)
            {
                Id = id;
                CrateType = crateType;
                FreeFromMinute = freeFromMinute;
            }
        }

        public readonly struct Arrival
        {
            public readonly string VehicleId, CrateType;
            public readonly int Minute, ServiceMinutes;

            public Arrival(string vehicleId, string crateType, int minute, int serviceMinutes)
            {
                VehicleId = vehicleId;
                CrateType = crateType;
                Minute = minute;
                ServiceMinutes = serviceMinutes;
            }
        }

        public readonly struct Assignment
        {
            public readonly Arrival Visit;
            public readonly string TipperId;
            public readonly int? StartMinute, EndMinute;
            public bool HasMatch => TipperId != null;

            internal Assignment(Arrival visit, string tipperId, int? start, int? end)
            {
                Visit = visit;
                TipperId = tipperId;
                StartMinute = start;
                EndMinute = end;
            }
        }

        // Scheduled includes one row per visit, even when no tipper accepts its crate type.
        public static (Status State, IReadOnlyList<Assignment> Rows) Schedule(
            CargoFit.Feature? declared, IReadOnlyList<Tipper> tippers, IReadOnlyList<Arrival> arrivals)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return (fit == CargoFit.Verdict.Unknown ? Status.Unknown : Status.Incompatible,
                    Array.Empty<Assignment>());

            var invalid = (Status.InvalidData, Array.Empty<Assignment>());
            if (tippers == null || arrivals == null) return invalid;

            var free = new Dictionary<string, int>(StringComparer.Ordinal);
            foreach (var tipper in tippers)
            {
                if (string.IsNullOrWhiteSpace(tipper.Id) || string.IsNullOrWhiteSpace(tipper.CrateType)
                    || tipper.FreeFromMinute < 0 || free.ContainsKey(tipper.Id))
                    return invalid;
                free.Add(tipper.Id, tipper.FreeFromMinute);
            }

            var byType = tippers.ToLookup(t => t.CrateType, StringComparer.Ordinal);
            var rows = new List<Assignment>(arrivals.Count);
            // Stable ordering retains input order for repeated visits with identical keys.
            foreach (var visit in arrivals.OrderBy(v => v.Minute).ThenBy(v => v.VehicleId, StringComparer.Ordinal))
            {
                if (string.IsNullOrWhiteSpace(visit.VehicleId) || string.IsNullOrWhiteSpace(visit.CrateType)
                    || visit.Minute < 0 || visit.ServiceMinutes <= 0)
                    return invalid;

                string best = null;
                int start = 0;
                foreach (var candidate in byType[visit.CrateType])
                {
                    int earliest = Math.Max(visit.Minute, free[candidate.Id]);
                    if (best == null || earliest < start ||
                        (earliest == start && string.CompareOrdinal(candidate.Id, best) < 0))
                    {
                        best = candidate.Id;
                        start = earliest;
                    }
                }

                if (best == null)
                {
                    rows.Add(new Assignment(visit, null, null, null));
                    continue;
                }

                if (visit.ServiceMinutes > int.MaxValue - start) return invalid;
                int end = start + visit.ServiceMinutes;
                free[best] = end;
                rows.Add(new Assignment(visit, best, start, end));
            }
            return (Status.Scheduled, rows);
        }
    }
}
