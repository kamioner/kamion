using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Gameplay
{
    public static class CycleStageWheelPairs
    {
        public enum Side { Front, Rear }

        public readonly struct Wheel
        {
            public readonly string Id;
            public readonly string TeamId;
            public readonly string KitCode;
            public readonly Side Position;

            public Wheel(string id, string teamId, string kitCode, Side position)
            {
                Id = id;
                TeamId = teamId;
                KitCode = kitCode;
                Position = position;
            }
        }

        public sealed class Plan
        {
            public IReadOnlyList<(Wheel Front, Wheel Rear)> Pairs { get; }
            public IReadOnlyList<Wheel> Unpaired { get; }

            internal Plan(List<(Wheel, Wheel)> pairs, List<Wheel> unpaired)
            {
                Pairs = pairs.AsReadOnly();
                Unpaired = unpaired.AsReadOnly();
            }
        }

        // Brak par jest poprawnym planem. Brak planu oznacza blokadę transportu.
        public static (CargoFit.Verdict Status, Plan Plan) Build(
            CargoFit.Feature? declared, IReadOnlyList<Wheel> wheels)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (fit.Status, null);

            if (wheels == null) throw new ArgumentNullException(nameof(wheels));
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var wheel in wheels)
            {
                if (string.IsNullOrWhiteSpace(wheel.Id) ||
                    string.IsNullOrWhiteSpace(wheel.TeamId) ||
                    string.IsNullOrWhiteSpace(wheel.KitCode) ||
                    (wheel.Position != Side.Front && wheel.Position != Side.Rear))
                    throw new ArgumentException("Niepoprawne dane koła.", nameof(wheels));
                if (!ids.Add(wheel.Id))
                    throw new ArgumentException("Powtórzone ID koła: " + wheel.Id, nameof(wheels));
            }

            var pairs = new List<(Wheel Front, Wheel Rear)>();
            var unpaired = new List<Wheel>();
            // GroupBy zachowuje kolejność ID wewnątrz grupy. Krotka porównuje napisy ordinal.
            var groups = wheels.OrderBy(w => w.Id, StringComparer.Ordinal)
                .GroupBy(w => (w.TeamId, w.KitCode));
            foreach (var group in groups)
            {
                var rears = new Queue<Wheel>(group.Where(w => w.Position == Side.Rear));
                foreach (var front in group.Where(w => w.Position == Side.Front))
                {
                    if (rears.Count == 0) unpaired.Add(front);
                    else pairs.Add((front, rears.Dequeue()));
                }
                unpaired.AddRange(rears);
            }

            pairs.Sort((a, b) => string.CompareOrdinal(a.Front.Id, b.Front.Id));
            unpaired.Sort((a, b) => string.CompareOrdinal(a.Id, b.Id));
            return (fit.Status, new Plan(pairs, unpaired));
        }
    }
}
