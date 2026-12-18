using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class NurseryCells
    {
        public enum Outcome { Unknown, Incompatible, InvalidInput, NoSolution, Fulfilled }

        // Zero-based indices are local to each tray. One seedling per occupied cell.
        public readonly struct Tray
        {
            public readonly int Capacity;
            public readonly IReadOnlyList<int> Occupied;
            public readonly IReadOnlyList<int> Losses;

            public Tray(int capacity, IReadOnlyList<int> occupied, IReadOnlyList<int> losses)
            {
                Capacity = capacity;
                Occupied = occupied;
                Losses = losses;
            }
        }

        // NoSolution retains the counts when the available trays cannot fill the order.
        public static (Outcome Status, long Live, long Shortfall) Count(
            CargoFit.Feature? declared, long ordered, IReadOnlyList<Tray> trays)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status == CargoFit.Verdict.Unknown)
                return (Outcome.Unknown, 0, 0);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (Outcome.Incompatible, 0, 0);
            if (ordered < 0 || trays == null)
                return (Outcome.InvalidInput, 0, 0);

            long live = 0;
            var cells = new HashSet<int>();
            foreach (var tray in trays)
            {
                if (tray.Capacity <= 0 || tray.Occupied == null || tray.Losses == null)
                    return (Outcome.InvalidInput, 0, 0);

                cells.Clear();
                foreach (int index in tray.Occupied)
                    if (index < 0 || index >= tray.Capacity || !cells.Add(index))
                        return (Outcome.InvalidInput, 0, 0);

                foreach (int index in tray.Losses)
                    if (!cells.Remove(index))
                        return (Outcome.InvalidInput, 0, 0);

                // At most int.MaxValue trays of int.MaxValue cells each.
                live = checked(live + cells.Count);
            }

            return live < ordered
                ? (Outcome.NoSolution, live, ordered - live)
                : (Outcome.Fulfilled, live, 0L);
        }
    }
}
