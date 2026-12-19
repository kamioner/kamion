using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class BerryPickupOrder
    {
        public enum Outcome { Unknown, Incompatible, InvalidData, Infeasible, Selected }

        public readonly struct Stop
        {
            public readonly string Id;
            public readonly long ReadyMinute, ServiceMinutes, DeadlineMinute;

            public Stop(string id, long readyMinute, long serviceMinutes, long deadlineMinute)
            {
                Id = id;
                ReadyMinute = readyMinute;
                ServiceMinutes = serviceMinutes;
                DeadlineMinute = deadlineMinute;
            }
        }

        public sealed class Visit
        {
            public Stop Stop { get; }
            public long ArrivalMinute { get; }
            public long WaitMinutes { get; }
            public long FinishMinute { get; }
            public long LateMinutes => Math.Max(0, FinishMinute - Stop.DeadlineMinute);

            internal Visit(Stop stop, long arrival)
            {
                Stop = stop;
                ArrivalMinute = arrival;
                long start = Math.Max(arrival, stop.ReadyMinute);
                WaitMinutes = start - arrival;
                FinishMinute = checked(start + stop.ServiceMinutes);
            }
        }

        public sealed class Route
        {
            public string FirstId { get; }
            public string SecondId { get; }
            public IReadOnlyList<Visit> Visits { get; }
            public (string From, string To)? MissingLeg { get; }
            public long? UnloadedMinute => Visits.Count == 3 ? Visits[2].FinishMinute : (long?)null;
            public bool Feasible { get; }

            internal Route(string depot, long departure, Stop[] stops, long?[,] minutes, int first, int second)
            {
                FirstId = stops[first].Id;
                SecondId = stops[second].Id;
                var visits = new List<Visit>(3);
                Visits = visits.AsReadOnly();
                int from = 0;
                bool onTime = true;
                foreach (int to in new[] { first, second, 3 })
                {
                    long? travel = minutes[from, to];
                    if (!travel.HasValue)
                    {
                        MissingLeg = (from == 0 ? depot : stops[from].Id, stops[to].Id);
                        return;
                    }
                    var visit = new Visit(stops[to], checked(departure + travel.Value));
                    visits.Add(visit);
                    onTime &= visit.LateMinutes == 0;
                    departure = visit.FinishMinute;
                    from = to;
                }
                Feasible = onTime;
            }
        }

        public sealed class Result
        {
            public Outcome Status { get; }
            public IReadOnlyList<CargoFit.Feature> Missing { get; }
            public Route AB { get; }
            public Route BA { get; }
            public Route Best { get; }

            internal Result(Outcome status, IReadOnlyList<CargoFit.Feature> missing,
                Route ab = null, Route ba = null, Route best = null)
            {
                Status = status;
                Missing = missing;
                AB = ab;
                BA = ba;
                Best = best;
            }
        }

        // Rows are origins, columns destinations: depot, A, B, sorting facility.
        // Null means no connection. Absolute simulation minutes never wrap at midnight.
        public static Result Compare(CargoFit.Feature? declared, string depot, long departureMinute,
            Stop a, Stop b, Stop sorting, long?[,] travelMinutes)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Refrigeration | CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return new Result(fit.Status == CargoFit.Verdict.Unknown ? Outcome.Unknown : Outcome.Incompatible,
                    fit.Missing);

            var stops = new[] { default(Stop), a, b, sorting };
            if (departureMinute < 0 || !Valid(depot, stops, travelMinutes))
                return new Result(Outcome.InvalidData, fit.Missing);

            try
            {
                var ab = new Route(depot, departureMinute, stops, travelMinutes, 1, 2);
                var ba = new Route(depot, departureMinute, stops, travelMinutes, 2, 1);
                Route best = ab.Feasible ? ab : null;
                if (ba.Feasible && (best == null || ba.UnloadedMinute < best.UnloadedMinute ||
                    (ba.UnloadedMinute == best.UnloadedMinute && string.CompareOrdinal(b.Id, a.Id) < 0)))
                    best = ba;
                return new Result(best == null ? Outcome.Infeasible : Outcome.Selected, fit.Missing, ab, ba, best);
            }
            catch (OverflowException)
            {
                return new Result(Outcome.InvalidData, fit.Missing);
            }
        }

        private static bool Valid(string depot, Stop[] stops, long?[,] minutes)
        {
            if (minutes == null || minutes.GetLength(0) != 4 || minutes.GetLength(1) != 4 ||
                minutes.GetLowerBound(0) != 0 || minutes.GetLowerBound(1) != 0) return false;

            var ids = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < 4; i++)
            {
                Stop stop = stops[i];
                string id = i == 0 ? depot : stop.Id;
                if (string.IsNullOrWhiteSpace(id) || id != id.Trim() || !ids.Add(id)) return false;
                foreach (char c in id)
                    if (char.IsControl(c)) return false;
                if (i != 0 && (stop.ReadyMinute < 0 || stop.ServiceMinutes <= 0 ||
                    stop.DeadlineMinute <= stop.ReadyMinute)) return false;
                for (int j = 0; j < 4; j++)
                    if (minutes[i, j] < 0 || (i == j && minutes[i, j] > 0)) return false;
            }
            return true;
        }
    }
}
