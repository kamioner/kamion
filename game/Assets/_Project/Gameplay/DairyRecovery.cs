using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class DairyRecovery
    {
        public enum Outcome { Unknown, Incompatible, InvalidInput, NoSolution, Selected }

        // Times are simulation minutes from one epoch. Capacity and quantity use the same unit.
        public readonly struct Point
        {
            public readonly string Id;
            public readonly IReadOnlyList<string> AcceptedKinds;
            public readonly int Capacity;
            public readonly long TravelMinutes, OpensAt, ClosesAt, ServiceMinutes;

            public Point(string id, IReadOnlyList<string> acceptedKinds, int capacity,
                long travelMinutes, long opensAt, long closesAt, long serviceMinutes)
            {
                Id = id;
                AcceptedKinds = acceptedKinds;
                Capacity = capacity;
                TravelMinutes = travelMinutes;
                OpensAt = opensAt;
                ClosesAt = closesAt;
                ServiceMinutes = serviceMinutes;
            }
        }

        // Completion must fall strictly before both closing and batch expiry.
        public static (Outcome Status, string PointId, long? FinishedAt) Choose(
            CargoFit.Feature? declared, string kind, int quantity, long now, long expiresAt,
            IReadOnlyList<Point> points)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets | CargoFit.Feature.Refrigeration, declared);
            if (fit.Status == CargoFit.Verdict.Unknown) return (Outcome.Unknown, null, null);
            if (fit.Status != CargoFit.Verdict.Compatible) return (Outcome.Incompatible, null, null);

            if (string.IsNullOrWhiteSpace(kind) || quantity <= 0 || now < 0 || expiresAt < 0 || points == null)
                return (Outcome.InvalidInput, null, null);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            string bestId = null;
            long bestFinish = expiresAt;
            for (int i = 0; i < points.Count; i++)
            {
                Point point = points[i];
                if (string.IsNullOrWhiteSpace(point.Id) || !ids.Add(point.Id) ||
                    point.AcceptedKinds == null || point.Capacity < 0 ||
                    point.OpensAt < 0 || point.ClosesAt <= point.OpensAt ||
                    point.ServiceMinutes < 0 || point.TravelMinutes < 0 ||
                    point.TravelMinutes > long.MaxValue - now)
                    return (Outcome.InvalidInput, null, null);

                bool accepts = false;
                for (int j = 0; j < point.AcceptedKinds.Count; j++)
                {
                    string accepted = point.AcceptedKinds[j];
                    if (string.IsNullOrWhiteSpace(accepted)) return (Outcome.InvalidInput, null, null);
                    if (string.Equals(accepted, kind, StringComparison.Ordinal)) accepts = true;
                }

                long start = Math.Max(now + point.TravelMinutes, point.OpensAt);
                if (point.ServiceMinutes > long.MaxValue - start)
                    return (Outcome.InvalidInput, null, null);

                long finish = start + point.ServiceMinutes;
                if (!accepts || point.Capacity < quantity || finish >= point.ClosesAt || finish >= expiresAt)
                    continue;

                if (finish < bestFinish || (finish == bestFinish && string.CompareOrdinal(point.Id, bestId) < 0))
                {
                    bestId = point.Id;
                    bestFinish = finish;
                }
            }

            if (bestId == null) return (Outcome.NoSolution, null, null);
            return (Outcome.Selected, bestId, bestFinish);
        }
    }
}
