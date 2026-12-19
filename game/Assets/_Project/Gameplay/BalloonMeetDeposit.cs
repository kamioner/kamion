using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class BalloonMeetDeposit
    {
        public enum State { Open, Released, AwaitingAssessment }

        public sealed class Report
        {
            // Returns in event order, followed by outstanding stands in ordinal ID order.
            public IReadOnlyList<(string StandId, long AmountGr, State Status)> Rows { get; }
            public long CollectedGr { get; }
            public long ReleasedGr { get; }
            public long AwaitingAssessmentGr { get; }
            public long OpenGr { get; }

            internal Report(long collected, List<(string StandId, long AmountGr, State Status)> rows)
            {
                CollectedGr = collected;
                Rows = rows.AsReadOnly();
                checked
                {
                    foreach (var row in rows)
                    {
                        switch (row.Status)
                        {
                            case State.Open: OpenGr += row.AmountGr; break;
                            case State.Released: ReleasedGr += row.AmountGr; break;
                            case State.AwaitingAssessment: AwaitingAssessmentGr += row.AmountGr; break;
                        }
                    }
                    if (OpenGr + ReleasedGr + AwaitingAssessmentGr != collected)
                        throw new InvalidOperationException("Deposit totals do not balance.");
                }
            }
        }

        public static (CargoFit.Verdict Status, Report Result) Settle(CargoFit.Feature? declared,
            IEnumerable<(string StandId, long AmountGr)> deposits,
            IEnumerable<(string StandId, bool Damaged)> returns)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (status != CargoFit.Verdict.Compatible) return (status, null);
            if (deposits == null) throw new ArgumentNullException(nameof(deposits));
            if (returns == null) throw new ArgumentNullException(nameof(returns));

            var open = new SortedDictionary<string, long>(StringComparer.Ordinal);
            long collected = 0;
            foreach (var deposit in deposits)
            {
                if (string.IsNullOrWhiteSpace(deposit.StandId) || open.ContainsKey(deposit.StandId))
                    throw new ArgumentException("Missing or duplicate stand ID.", nameof(deposits));
                if (deposit.AmountGr <= 0)
                    throw new ArgumentOutOfRangeException(nameof(deposits), "Expected a positive deposit.");
                open.Add(deposit.StandId, deposit.AmountGr);
                collected = checked(collected + deposit.AmountGr);
            }

            var rows = new List<(string, long, State)>();
            foreach (var item in returns)
            {
                if (string.IsNullOrWhiteSpace(item.StandId) || !open.TryGetValue(item.StandId, out long amount))
                    throw new ArgumentException("Missing, unknown or already returned stand ID.", nameof(returns));
                open.Remove(item.StandId);
                rows.Add((item.StandId, amount, item.Damaged ? State.AwaitingAssessment : State.Released));
            }
            foreach (var pair in open)
                rows.Add((pair.Key, pair.Value, State.Open));

            return (status, new Report(collected, rows));
        }
    }
}
