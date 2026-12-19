using System;

namespace Game.Gameplay
{
    public static class MiniGolfRental
    {
        public readonly struct Charge
        {
            public readonly long StartedPeriods;
            public readonly long AmountGrosze;

            internal Charge(long startedPeriods, long amountGrosze)
            {
                StartedPeriods = startedPeriods;
                AmountGrosze = amountGrosze;
            }
        }

        // Continuous simulation minutes. The contract caps money only.
        public static (CargoFit.Verdict Status, Charge? Result) Calculate(
            CargoFit.Feature? declared, string contractId, long dueMinute, long returnMinute,
            long graceMinutes, long periodMinutes, long rateGrosze, long limitGrosze)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (status != CargoFit.Verdict.Compatible) return (status, null);

            if (string.IsNullOrWhiteSpace(contractId))
                throw new ArgumentException("Missing contract ID.", nameof(contractId));
            if (dueMinute < 0) throw new ArgumentOutOfRangeException(nameof(dueMinute));
            if (returnMinute < 0) throw new ArgumentOutOfRangeException(nameof(returnMinute));
            if (graceMinutes < 0) throw new ArgumentOutOfRangeException(nameof(graceMinutes));
            if (periodMinutes <= 0) throw new ArgumentOutOfRangeException(nameof(periodMinutes));
            if (rateGrosze < 0) throw new ArgumentOutOfRangeException(nameof(rateGrosze));
            if (limitGrosze < 0) throw new ArgumentOutOfRangeException(nameof(limitGrosze));

            long late = returnMinute - dueMinute;
            if (late <= graceMinutes) return (status, new Charge(0, 0));

            long periods = 1 + (late - graceMinutes - 1) / periodMinutes;
            // Compare before multiplying so even an uncapped fee above Int64 stays safe.
            long amount = rateGrosze > limitGrosze / periods ? limitGrosze : periods * rateGrosze;
            return (status, new Charge(periods, amount));
        }
    }
}
