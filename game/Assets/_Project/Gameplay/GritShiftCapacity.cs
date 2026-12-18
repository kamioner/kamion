using System;

namespace Game.Gameplay
{
    public static class GritShiftCapacity
    {
        public enum Status { Unknown, Incompatible, InvalidInput, NoPlan, Success }

        // Okno [nowMinute, shiftEndMinute) obejmuje też jeden powrót do garażu.
        public static (Status Outcome, long Cycles, long MassKg) Calculate(
            string shiftId, CargoFit.Feature? declared, long nowMinute, long shiftEndMinute,
            long garageReturnMinutes, long cycleMinutes, long stockKg, long payloadKg)
        {
            var fit = CargoFit.Check(CargoFit.Feature.LooseBulk, declared);
            if (fit.Status == CargoFit.Verdict.Unknown)
                return (Status.Unknown, 0, 0);
            if (fit.Status == CargoFit.Verdict.Incompatible)
                return (Status.Incompatible, 0, 0);

            if (string.IsNullOrWhiteSpace(shiftId) || nowMinute < 0 || shiftEndMinute < nowMinute ||
                garageReturnMinutes < 0 || cycleMinutes <= 0 || stockKg < 0 || payloadKg <= 0)
                return (Status.InvalidInput, 0, 0);

            long remaining = shiftEndMinute - nowMinute;
            if (remaining <= garageReturnMinutes)
                return (Status.NoPlan, 0, 0);

            long byTime = (remaining - garageReturnMinutes) / cycleMinutes;
            long cycles = Math.Min(byTime, stockKg / payloadKg);
            if (cycles == 0)
                return (Status.NoPlan, 0, 0);

            // Limit zapasu gwarantuje, że iloczyn nie przekroczy stockKg.
            return (Status.Success, cycles, checked(cycles * payloadKg));
        }
    }
}
