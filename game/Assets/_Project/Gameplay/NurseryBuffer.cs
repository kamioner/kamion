using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class NurseryBuffer
    {
        public enum Status { Unknown, Incompatible, InvalidInput, NoSolution, Success }

        // Minutes from the simulation epoch. Negative deltas issue pallets, positive ones receive them.
        // The new delivery follows all recorded movements in its minute.
        public static (Status Status, int FreePallets) Check(
            CargoFit.Feature? declared, int capacity, int initial, long deliveryMinute,
            IReadOnlyList<(long Minute, int Delta)> movements)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status == CargoFit.Verdict.Unknown) return (Status.Unknown, 0);
            if (fit.Status == CargoFit.Verdict.Incompatible) return (Status.Incompatible, 0);

            if (initial < 0 || initial > capacity || deliveryMinute < 0 || movements == null)
                return (Status.InvalidInput, 0);

            var history = new List<(long Minute, int Delta)>();
            foreach (var movement in movements)
            {
                if (movement.Minute > deliveryMinute) continue;
                if (movement.Minute < 0 || movement.Delta == 0) return (Status.InvalidInput, 0);
                history.Add(movement);
            }

            // Tuple order puts issues first. Within each sign occupancy changes monotonically.
            history.Sort();
            long occupied = initial;
            foreach (var movement in history)
            {
                occupied += movement.Delta;
                if (occupied < 0 || occupied > capacity) return (Status.InvalidInput, 0);
            }

            int free = capacity - (int)occupied;
            return (free == 0 ? Status.NoSolution : Status.Success, free);
        }
    }
}
