using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class CragResetDelay
    {
        public enum Outcome { NoPlan, InvalidData, Infeasible, Complete }

        public readonly struct Zone
        {
            public readonly string Id;
            public readonly long PlannedMinute;
            public readonly IReadOnlyList<string> Required;

            public Zone(string id, long plannedMinute, params string[] required)
            {
                Id = id;
                PlannedMinute = plannedMinute;
                Required = required;
            }
        }

        public sealed class Result
        {
            public CargoFit.Verdict Verdict { get; }
            public Outcome Status { get; }
            public IReadOnlyList<(string ZoneId, long DelayMinutes, string CriticalId)> Starts { get; }
            public IReadOnlyList<(string ZoneId, IReadOnlyList<string> CrateIds)> Missing { get; }

            internal Result(CargoFit.Verdict verdict, Outcome status,
                List<(string, long, string)> starts = null,
                List<(string, IReadOnlyList<string>)> missing = null)
            {
                Verdict = verdict;
                Status = status;
                Starts = starts?.AsReadOnly();
                Missing = missing?.AsReadOnly();
            }
        }

        // Crates are defined independently of delivery events so an unknown ID
        // is distinguishable from a valid crate that has yet to arrive.
        public static Result Evaluate(CargoFit.Feature? declared, IReadOnlyList<string> crates,
            IReadOnlyList<Zone> zones, IReadOnlyList<(string CrateId, long Minute)> deliveries)
        {
            var verdict = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (verdict != CargoFit.Verdict.Compatible)
                return new Result(verdict, Outcome.NoPlan);

            Result Invalid() => new Result(verdict, Outcome.InvalidData);
            if (crates == null || zones == null || deliveries == null) return Invalid();

            var known = new HashSet<string>(StringComparer.Ordinal);
            foreach (string id in crates)
                if (string.IsNullOrWhiteSpace(id) || !known.Add(id)) return Invalid();

            var arrivals = new Dictionary<string, long>(StringComparer.Ordinal);
            foreach (var delivery in deliveries)
            {
                if (delivery.Minute < 0 || !known.Contains(delivery.CrateId) ||
                    arrivals.ContainsKey(delivery.CrateId)) return Invalid();
                arrivals.Add(delivery.CrateId, delivery.Minute);
            }

            var starts = new List<(string ZoneId, long DelayMinutes, string CriticalId)>();
            var missing = new List<(string ZoneId, IReadOnlyList<string> CrateIds)>();
            var zoneIds = new HashSet<string>(StringComparer.Ordinal);
            foreach (var zone in zones)
            {
                if (string.IsNullOrWhiteSpace(zone.Id) || !zoneIds.Add(zone.Id) ||
                    zone.PlannedMinute < 0 || zone.Required == null) return Invalid();

                var seen = new HashSet<string>(StringComparer.Ordinal);
                var absent = new List<string>();
                long last = 0;
                string critical = null;
                foreach (string id in zone.Required)
                {
                    if (!known.Contains(id) || !seen.Add(id)) return Invalid();
                    if (!arrivals.TryGetValue(id, out long minute))
                        absent.Add(id);
                    else if (critical == null || minute > last ||
                        (minute == last && string.CompareOrdinal(id, critical) < 0))
                    {
                        last = minute;
                        critical = id;
                    }
                }

                if (absent.Count > 0)
                {
                    absent.Sort(StringComparer.Ordinal);
                    missing.Add((zone.Id, absent.AsReadOnly()));
                }
                else
                {
                    long delay = last > zone.PlannedMinute ? checked(last - zone.PlannedMinute) : 0;
                    starts.Add((zone.Id, delay, critical));
                }
            }

            starts.Sort((a, b) => string.CompareOrdinal(a.ZoneId, b.ZoneId));
            missing.Sort((a, b) => string.CompareOrdinal(a.ZoneId, b.ZoneId));
            return new Result(verdict, missing.Count == 0 ? Outcome.Complete : Outcome.Infeasible,
                starts, missing);
        }
    }
}
