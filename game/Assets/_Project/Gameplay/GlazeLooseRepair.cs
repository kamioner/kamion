using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class GlazeLooseRepair
    {
        public readonly struct LooseStock
        {
            public readonly string SeriesId;
            public readonly int Pieces;

            public LooseStock(string seriesId, int pieces)
            {
                SeriesId = seriesId;
                Pieces = pieces;
            }
        }

        public readonly struct Carton
        {
            public readonly string Id;
            public readonly string SeriesId;

            public Carton(string id, string seriesId)
            {
                Id = id;
                SeriesId = seriesId;
            }
        }

        public sealed class Result
        {
            public IReadOnlyList<string> OpenedIds { get; }
            // Only the requested series changes.
            public int RemainingLoose { get; }
            public int Unmet { get; }

            internal Result(List<string> opened, int remainingLoose, int unmet)
            {
                OpenedIds = opened.AsReadOnly();
                RemainingLoose = remainingLoose;
                Unmet = unmet;
            }
        }

        public static (CargoFit.Verdict Status, Result Repair) Plan(
            CargoFit.Feature? declared, string seriesId, int missing, int piecesPerCarton,
            IReadOnlyList<LooseStock> loose, IReadOnlyList<Carton> cartons)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible) return (fit.Status, null);

            RequireId(seriesId, nameof(seriesId));
            if (missing < 0) throw new ArgumentOutOfRangeException(nameof(missing));
            if (piecesPerCarton <= 0) throw new ArgumentOutOfRangeException(nameof(piecesPerCarton));
            if (loose == null) throw new ArgumentNullException(nameof(loose));
            if (cartons == null) throw new ArgumentNullException(nameof(cartons));

            int available = 0;
            var series = new HashSet<string>(StringComparer.Ordinal);
            foreach (var stock in loose)
            {
                RequireId(stock.SeriesId, nameof(loose));
                if (stock.Pieces < 0) throw new ArgumentOutOfRangeException(nameof(loose));
                if (!series.Add(stock.SeriesId))
                    throw new ArgumentException("Duplicate loose stock series.", nameof(loose));
                if (stock.SeriesId == seriesId) available = stock.Pieces;
            }

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var matching = new List<string>();
            foreach (var carton in cartons)
            {
                RequireId(carton.Id, nameof(cartons));
                RequireId(carton.SeriesId, nameof(cartons));
                if (!ids.Add(carton.Id))
                    throw new ArgumentException("Duplicate carton ID.", nameof(cartons));
                if (carton.SeriesId == seriesId) matching.Add(carton.Id);
            }

            // Subtract only while positive. The balance stays within [-int.MaxValue, int.MaxValue].
            int balance = checked(missing - available);
            var opened = new List<string>();
            if (balance > 0)
            {
                matching.Sort(StringComparer.Ordinal);
                foreach (string id in matching)
                {
                    opened.Add(id);
                    balance = checked(balance - piecesPerCarton);
                    if (balance <= 0) break;
                }
            }

            return (fit.Status, new Result(opened, Math.Max(0, -balance), Math.Max(0, balance)));
        }

        private static void RequireId(string id, string parameter)
        {
            if (string.IsNullOrWhiteSpace(id))
                throw new ArgumentException("Missing ID.", parameter);
        }
    }
}
