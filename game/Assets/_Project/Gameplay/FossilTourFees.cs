using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class FossilTourFees
    {
        public readonly struct Settlement
        {
            public readonly long TotalGrosze;
            public readonly long DueGrosze;
            public readonly long RefundGrosze;

            internal Settlement(long total, long advance)
            {
                TotalGrosze = total;
                DueGrosze = Math.Max(0L, total - advance);
                RefundGrosze = Math.Max(0L, advance - total);
            }
        }

        // Missing confirmations leave stages unbilled. Conflicting decisions invalidate the tour data.
        public static (CargoFit.Verdict Status, Settlement? Result) Settle(
            CargoFit.Feature? declared,
            IReadOnlyList<(string HallId, long RateGrosze)> rates,
            IReadOnlyList<(string StageId, string HallId)> stages,
            IReadOnlyList<(string StageId, bool Accepted)> confirmations,
            long advanceGrosze)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (fit.Status, null);

            if (rates == null) throw new ArgumentNullException(nameof(rates));
            if (stages == null) throw new ArgumentNullException(nameof(stages));
            if (confirmations == null) throw new ArgumentNullException(nameof(confirmations));
            if (advanceGrosze < 0) throw new ArgumentOutOfRangeException(nameof(advanceGrosze));

            var byHall = new Dictionary<string, long>(StringComparer.Ordinal);
            foreach (var (hall, rate) in rates)
            {
                if (rate < 0) throw new ArgumentOutOfRangeException(nameof(rates));
                if (string.IsNullOrWhiteSpace(hall) || !byHall.TryAdd(hall, rate))
                    throw new ArgumentException("Missing or duplicate hall ID.", nameof(rates));
            }

            var byStage = new Dictionary<string, long>(StringComparer.Ordinal);
            foreach (var (stage, hall) in stages)
            {
                if (string.IsNullOrWhiteSpace(hall) || !byHall.TryGetValue(hall, out long rate))
                    throw new ArgumentException("Missing or unknown hall ID.", nameof(stages));
                if (string.IsNullOrWhiteSpace(stage) || !byStage.TryAdd(stage, rate))
                    throw new ArgumentException("Missing or duplicate stage ID.", nameof(stages));
            }

            var decisions = new Dictionary<string, bool>(StringComparer.Ordinal);
            foreach (var (stage, accepted) in confirmations)
            {
                if (string.IsNullOrWhiteSpace(stage) || !byStage.ContainsKey(stage))
                    throw new ArgumentException("Missing or unknown stage ID.", nameof(confirmations));
                if (!decisions.TryAdd(stage, accepted) && decisions[stage] != accepted)
                    throw new ArgumentException("Conflicting stage confirmations.", nameof(confirmations));
            }

            long total = 0;
            foreach (var (stage, _) in stages)
                if (decisions.TryGetValue(stage, out bool accepted) && accepted)
                    total = checked(total + byStage[stage]);

            return (fit.Status, new Settlement(total, advanceGrosze));
        }
    }
}
