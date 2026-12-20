using System;
using System.Collections;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class DomeSeats
    {
        public enum Status { CargoBlocked, InvalidInput, NoSeats, Planned }

        // Only a planned visit has groups. An empty school needs no shows.
        public static (CargoFit.Verdict Cargo, Status State, Groups Groups) Plan(
            CargoFit.Feature? declared, int students, int capacity, int crew)
        {
            var cargo = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (cargo != CargoFit.Verdict.Compatible)
                return (cargo, Status.CargoBlocked, null);
            if (students < 0 || capacity < 0 || crew < 0)
                return (cargo, Status.InvalidInput, null);
            if (students == 0)
                return (cargo, Status.Planned, new Groups(0, 0, 0));

            int seats = capacity - crew;
            if (seats <= 0)
                return (cargo, Status.NoSeats, null);

            // Subtract before dividing to avoid overflow even at int.MaxValue.
            int count = 1 + (students - 1) / seats;
            int last = 1 + (students - 1) % seats;
            return (cargo, Status.Planned, new Groups(count, seats, last));
        }

        // Constant storage even when every student needs a separate show.
        public sealed class Groups : IReadOnlyList<int>
        {
            private readonly int full;
            private readonly int last;
            public int Count { get; }

            internal Groups(int count, int full, int last)
            {
                Count = count;
                this.full = full;
                this.last = last;
            }

            public int this[int index]
            {
                get
                {
                    if (index < 0 || index >= Count)
                        throw new ArgumentOutOfRangeException(nameof(index));
                    return index == Count - 1 ? last : full;
                }
            }

            public IEnumerator<int> GetEnumerator()
            {
                for (int i = 0; i < Count; i++)
                    yield return this[i];
            }

            IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
        }
    }
}
