using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Gameplay
{
    public static class SquashBallDotMatch
    {
        public readonly struct Court
        {
            public readonly string Id, Dot;
            public readonly int MinG, MaxG, Required;

            public Court(string id, string dot, int minG, int maxG, int required)
            {
                Id = id;
                Dot = dot;
                MinG = minG;
                MaxG = maxG;
                Required = required;
            }
        }

        public readonly struct Ball
        {
            public readonly string Id, CourtId, Dot;
            public readonly int MassG;
            public readonly bool Damaged;

            public Ball(string id, string courtId, string dot, int massG, bool damaged = false)
            {
                Id = id;
                CourtId = courtId;
                Dot = dot;
                MassG = massG;
                Damaged = damaged;
            }
        }

        public enum Reason { Damaged, WrongDot, OutsideMass }
        public enum Outcome { Blocked, InvalidData, Infeasible, Covered }

        public sealed class Allocation
        {
            private readonly List<string> selected = new List<string>();
            private readonly List<(string Id, Reason Reason)> rejected = new List<(string, Reason)>();
            private readonly Court court;

            public string CourtId => court.Id;
            public int Missing => court.Required - selected.Count;
            public IReadOnlyList<string> Selected => selected.AsReadOnly();
            public IReadOnlyList<(string Id, Reason Reason)> Rejected => rejected.AsReadOnly();

            internal Allocation(Court court) => this.court = court;

            // Report one reason per ball, even after the demand is met.
            internal void Consider(Ball ball)
            {
                if (ball.Damaged)
                    rejected.Add((ball.Id, Reason.Damaged));
                else if (ball.Dot != court.Dot)
                    rejected.Add((ball.Id, Reason.WrongDot));
                else if (ball.MassG < court.MinG || ball.MassG > court.MaxG)
                    rejected.Add((ball.Id, Reason.OutsideMass));
                else if (Missing > 0)
                    selected.Add(ball.Id);
            }
        }

        public static (CargoFit.Verdict Fit, Outcome Status, IReadOnlyList<Allocation> Results)
            Match(CargoFit.Feature? declared, IReadOnlyList<Court> courts, IReadOnlyList<Ball> balls)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return (fit, Outcome.Blocked, null);
            if (courts == null || balls == null)
                return (fit, Outcome.InvalidData, null);

            var byCourt = new SortedDictionary<string, Allocation>(StringComparer.Ordinal);
            foreach (var court in courts)
            {
                if (string.IsNullOrWhiteSpace(court.Id) || string.IsNullOrWhiteSpace(court.Dot) ||
                    court.MinG <= 0 || court.MaxG < court.MinG || court.Required < 0 ||
                    byCourt.ContainsKey(court.Id))
                    return (fit, Outcome.InvalidData, null);
                byCourt.Add(court.Id, new Allocation(court));
            }

            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var ball in balls.OrderBy(b => b.Id, StringComparer.Ordinal))
            {
                if (string.IsNullOrWhiteSpace(ball.Id) || !ids.Add(ball.Id) ||
                    string.IsNullOrWhiteSpace(ball.CourtId) || !byCourt.TryGetValue(ball.CourtId, out var target) ||
                    string.IsNullOrWhiteSpace(ball.Dot) || ball.MassG <= 0)
                    return (fit, Outcome.InvalidData, null);
                target.Consider(ball);
            }

            var results = byCourt.Values.ToArray();
            var status = results.Any(r => r.Missing > 0) ? Outcome.Infeasible : Outcome.Covered;
            return (fit, status, results);
        }
    }
}
