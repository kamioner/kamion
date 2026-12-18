using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class LaneServiceLift
    {
        public readonly struct Pallet
        {
            public readonly string Id;
            public readonly long MassG;

            public Pallet(string id, long massG)
            {
                Id = id;
                MassG = massG;
            }
        }

        public sealed class Schedule
        {
            public IReadOnlyList<IReadOnlyList<Pallet>> Trips { get; }
            public IReadOnlyList<Pallet> SetAside { get; }

            internal Schedule(List<IReadOnlyList<Pallet>> trips, List<Pallet> setAside)
            {
                Trips = trips.AsReadOnly();
                SetAside = setAside.AsReadOnly();
            }
        }

        // Brak zgodności kończy sprawdzanie przed odczytem kolejki.
        // Błędne dane zgłaszamy wyjątkiem, niewykonalne przewozy trafiają do SetAside.
        public static (CargoFit.Verdict Status, Schedule Result) Plan(
            CargoFit.Feature? declared, int slots, long capacityG, long cartG,
            IReadOnlyList<Pallet> queue)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (fit.Status, null);

            if (slots <= 0) throw new ArgumentOutOfRangeException(nameof(slots));
            if (capacityG <= 0) throw new ArgumentOutOfRangeException(nameof(capacityG));
            if (cartG < 0) throw new ArgumentOutOfRangeException(nameof(cartG));
            if (queue == null) throw new ArgumentNullException(nameof(queue));

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var trips = new List<IReadOnlyList<Pallet>>();
            var setAside = new List<Pallet>();
            var cabin = new List<Pallet>();
            long payloadG = capacityG - cartG;
            long remainingG = payloadG;

            foreach (var pallet in queue)
            {
                if (string.IsNullOrWhiteSpace(pallet.Id) || !ids.Add(pallet.Id))
                    throw new ArgumentException("Brak ID palety lub powtórzone ID.", nameof(queue));
                if (pallet.MassG <= 0)
                    throw new ArgumentOutOfRangeException(nameof(queue), "Masa palety musi być dodatnia.");

                if (pallet.MassG > payloadG)
                {
                    setAside.Add(pallet);
                    continue;
                }

                // Porównanie z rezerwą unika sumowania mas ponad long.MaxValue.
                if (cabin.Count == slots || pallet.MassG > remainingG)
                {
                    trips.Add(cabin.AsReadOnly());
                    cabin = new List<Pallet>();
                    remainingG = payloadG;
                }
                cabin.Add(pallet);
                remainingG -= pallet.MassG;
            }

            if (cabin.Count > 0) trips.Add(cabin.AsReadOnly());
            return (fit.Status, new Schedule(trips, setAside));
        }
    }
}
