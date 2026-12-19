using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class OrienteerDeadline
    {
        public readonly struct Stop
        {
            public readonly string TeamId;
            public readonly long TravelMinutes;
            public readonly long HandoverMinutes;
            public readonly long ReadyByMinute;

            // Travel starts at the base for the first team, otherwise at the previous stop.
            public Stop(string teamId, long travelMinutes, long handoverMinutes, long readyByMinute)
            {
                TeamId = teamId;
                TravelMinutes = travelMinutes;
                HandoverMinutes = handoverMinutes;
                ReadyByMinute = readyByMinute;
            }
        }

        public enum Status { CargoBlocked, InvalidData, Infeasible, Feasible }

        public readonly struct Deadline
        {
            public readonly long LatestDepartureMinute;
            public readonly long SlackMinutes;
            public readonly string LimitingTeamId;

            internal Deadline(long departure, long slack, string teamId)
            {
                LatestDepartureMinute = departure;
                SlackMinutes = slack;
                LimitingTeamId = teamId;
            }
        }

        // All times are absolute simulation minutes or durations. Negative slack means late.
        public static (CargoFit.Verdict Cargo, Status State, Deadline? Result) Calculate(
            CargoFit.Feature? declared, long nowMinute, IReadOnlyList<Stop> stops)
        {
            var cargo = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (cargo != CargoFit.Verdict.Compatible)
                return (cargo, Status.CargoBlocked, null);
            if (nowMinute < 0 || stops == null || stops.Count == 0)
                return (cargo, Status.InvalidData, null);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            long latest = long.MaxValue;
            string limiting = null;
            try
            {
                for (int i = stops.Count - 1; i >= 0; i--)
                {
                    Stop stop = stops[i];
                    if (string.IsNullOrWhiteSpace(stop.TeamId) || stop.TeamId.Trim() != stop.TeamId ||
                        !ids.Add(stop.TeamId) || stop.TravelMinutes < 0 ||
                        stop.HandoverMinutes < 0 || stop.ReadyByMinute < 0)
                        return (cargo, Status.InvalidData, null);

                    // Finish here by both this team's deadline and the next leg's latest start.
                    if (limiting == null || stop.ReadyByMinute < latest ||
                        (stop.ReadyByMinute == latest && string.CompareOrdinal(stop.TeamId, limiting) < 0))
                    {
                        latest = stop.ReadyByMinute;
                        limiting = stop.TeamId;
                    }
                    latest = checked(latest - stop.HandoverMinutes - stop.TravelMinutes);
                }

                long slack = checked(latest - nowMinute);
                return (cargo, slack < 0 ? Status.Infeasible : Status.Feasible,
                    new Deadline(latest, slack, limiting));
            }
            catch (OverflowException)
            {
                return (cargo, Status.InvalidData, null);
            }
        }
    }
}
