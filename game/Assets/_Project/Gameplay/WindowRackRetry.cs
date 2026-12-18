using System;

namespace Game.Gameplay
{
    public static class WindowRackRetry
    {
        public readonly struct Trip
        {
            public readonly string Id;
            public readonly long ExtraMl, OtherGr, FinishMinute;

            public Trip(string id, long extraMl, long otherGr, long finishMinute)
            {
                Id = id;
                ExtraMl = extraMl;
                OtherGr = otherGr;
                FinishMinute = finishMinute;
            }

            internal void Validate(string name)
            {
                if (string.IsNullOrWhiteSpace(Id))
                    throw new ArgumentException("Missing trip ID.", name);
                if (ExtraMl < 0 || OtherGr < 0 || FinishMinute < 0)
                    throw new ArgumentOutOfRangeException(name);
            }
        }

        public readonly struct Cost
        {
            public readonly Trip Trip;
            public readonly long FuelGr, LateHours, PenaltyGr, TotalGr;

            internal Cost(Trip trip, long deadlineMinute, int priceGrPerLitre, long penaltyGrPerHour)
            {
                Trip = trip;
                // The exact long × int product fits decimal even when it exceeds Int64.
                decimal fuel = (decimal)trip.ExtraMl * priceGrPerLitre / 1000m;
                FuelGr = (long)decimal.Round(fuel, 0, MidpointRounding.AwayFromZero);
                long late = trip.FinishMinute - deadlineMinute;
                LateHours = late <= 0 ? 0 : 1 + (late - 1) / 60;
                PenaltyGr = checked(LateHours * penaltyGrPerHour);
                TotalGr = checked(FuelGr + trip.OtherGr + PenaltyGr);
            }
        }

        public sealed class Plan
        {
            public readonly Cost Separate, Appended;
            public readonly long SavingsGr;
            public bool IsTie => SavingsGr == 0;

            // Both costs remain available in their original roles on a tie.
            public Cost First => IsTie
                ? (string.CompareOrdinal(Separate.Trip.Id, Appended.Trip.Id) < 0 ? Separate : Appended)
                : (Separate.TotalGr < Appended.TotalGr ? Separate : Appended);

            internal Plan(Cost separate, Cost appended)
            {
                Separate = separate;
                Appended = appended;
                SavingsGr = Math.Abs(separate.TotalGr - appended.TotalGr);
            }
        }

        public static (CargoFit.Verdict Verdict, Plan Plan) Compare(
            CargoFit.Feature? declared, Trip separate, Trip appended,
            long deadlineMinute, int priceGrPerLitre, long penaltyGrPerHour)
        {
            separate.Validate(nameof(separate));
            appended.Validate(nameof(appended));
            if (string.Equals(separate.Id, appended.Id, StringComparison.Ordinal))
                throw new ArgumentException("Duplicate trip ID.", nameof(appended));
            if (deadlineMinute < 0) throw new ArgumentOutOfRangeException(nameof(deadlineMinute));
            if (priceGrPerLitre < 0) throw new ArgumentOutOfRangeException(nameof(priceGrPerLitre));
            if (penaltyGrPerHour < 0) throw new ArgumentOutOfRangeException(nameof(penaltyGrPerHour));

            var verdict = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (verdict != CargoFit.Verdict.Compatible) return (verdict, null);

            return (verdict, new Plan(
                new Cost(separate, deadlineMinute, priceGrPerLitre, penaltyGrPerHour),
                new Cost(appended, deadlineMinute, priceGrPerLitre, penaltyGrPerHour)));
        }
    }
}
