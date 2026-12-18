using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class HoneyBreakage
    {
        public enum Status { Unknown, Incompatible, InvalidData, NoSolution, Completed }

        public readonly struct Carton
        {
            public readonly string Id;
            public readonly int JarCount;

            public Carton(string id, int jarCount)
            {
                Id = id;
                JarCount = jarCount;
            }
        }

        public readonly struct Report
        {
            public readonly string CartonId;
            public readonly int Position;

            public Report(string cartonId, int position)
            {
                CartonId = cartonId;
                Position = position;
            }
        }

        public readonly struct Receipt
        {
            public readonly string CartonId;
            public readonly int Accepted, Missing;

            internal Receipt(Carton carton, int missing)
            {
                CartonId = carton.Id;
                Missing = missing;
                Accepted = checked(carton.JarCount - missing);
            }
        }

        // An empty delivery has no receipt. Even a fully broken carton gets a row.
        public static (Status Status, IReadOnlyList<Receipt> Receipts) Evaluate(
            CargoFit.Feature? declared, IReadOnlyList<Carton> cartons, IReadOnlyList<Report> reports)
        {
            var none = Array.Empty<Receipt>();
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status == CargoFit.Verdict.Unknown) return (Status.Unknown, none);
            if (fit.Status != CargoFit.Verdict.Compatible) return (Status.Incompatible, none);
            if (cartons == null || reports == null) return (Status.InvalidData, none);

            var delivery = new SortedDictionary<string, Carton>(StringComparer.Ordinal);
            foreach (var carton in cartons)
            {
                if (string.IsNullOrWhiteSpace(carton.Id) || carton.JarCount <= 0 ||
                    delivery.ContainsKey(carton.Id))
                    return (Status.InvalidData, none);
                delivery.Add(carton.Id, carton);
            }

            var damage = new Dictionary<string, HashSet<int>>(StringComparer.Ordinal);
            foreach (var report in reports)
            {
                if (string.IsNullOrWhiteSpace(report.CartonId) ||
                    !delivery.TryGetValue(report.CartonId, out var carton) ||
                    report.Position < 1 || report.Position > carton.JarCount)
                    return (Status.InvalidData, none);

                if (!damage.TryGetValue(carton.Id, out var positions))
                    damage.Add(carton.Id, positions = new HashSet<int>());
                positions.Add(report.Position);
            }

            if (delivery.Count == 0) return (Status.NoSolution, none);
            var receipts = new List<Receipt>(delivery.Count);
            foreach (var carton in delivery.Values)
            {
                damage.TryGetValue(carton.Id, out var positions);
                receipts.Add(new Receipt(carton, positions?.Count ?? 0));
            }
            return (Status.Completed, receipts.AsReadOnly());
        }
    }
}
