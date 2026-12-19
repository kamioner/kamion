using System;

namespace Game.Gameplay
{
    public static class CinemaSeats
    {
        public readonly struct Delivery
        {
            public readonly long Chairs;
            public readonly long Stacks;
            public readonly int ChairsInLastStack;

            internal Delivery(long chairs, int stackCapacity)
            {
                Chairs = chairs;
                long fullStacks = chairs / stackCapacity;
                int remainder = (int)(chairs % stackCapacity);
                Stacks = fullStacks + (remainder == 0 ? 0 : 1);
                ChairsInLastStack = chairs == 0 ? 0 : remainder == 0 ? stackCapacity : remainder;
            }
        }

        public static (CargoFit.Verdict Status, Delivery? Plan) Calculate(
            int reservations, int reserve, int usableLocalSeats, int stackCapacity,
            CargoFit.Feature? declared)
        {
            if (reservations < 0) throw new ArgumentOutOfRangeException(nameof(reservations));
            if (reserve < 0) throw new ArgumentOutOfRangeException(nameof(reserve));
            if (usableLocalSeats < 0) throw new ArgumentOutOfRangeException(nameof(usableLocalSeats));
            if (stackCapacity <= 0) throw new ArgumentOutOfRangeException(nameof(stackCapacity));

            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (status != CargoFit.Verdict.Compatible)
                return (status, null);

            long chairs = Math.Max(0L, (long)reservations + reserve - usableLocalSeats);
            return (status, new Delivery(chairs, stackCapacity));
        }
    }
}
