using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class NewsprintMargin
    {
        public enum Decision { Unknown, Incompatible, InvalidData, Infeasible, Calculated }

        public readonly struct Rate
        {
            public readonly string Id;
            public readonly long PerCopyGr, PerReturnPackGr;

            public Rate(string id, long perCopyGr, long perReturnPackGr)
            {
                Id = id;
                PerCopyGr = perCopyGr;
                PerReturnPackGr = perReturnPackGr;
            }
        }

        public readonly struct Receipt
        {
            public readonly string Id;
            public readonly long AcceptedCopies, CollectedReturnPacks;

            public Receipt(string id, long acceptedCopies, long collectedReturnPacks)
            {
                Id = id;
                AcceptedCopies = acceptedCopies;
                CollectedReturnPacks = collectedReturnPacks;
            }
        }

        public readonly struct Line
        {
            public readonly string Id;
            public readonly long FreightGr, ReturnsGr;

            internal Line(string id, long freightGr, long returnsGr)
            {
                Id = id;
                FreightGr = freightGr;
                ReturnsGr = returnsGr;
            }
        }

        public sealed class Result
        {
            public readonly Decision Status;
            public readonly IReadOnlyList<Line> Points;
            public readonly long FreightGr, ReturnsGr, FuelGr, MarginGr;

            internal Result(Decision status)
            {
                Status = status;
                Points = Array.Empty<Line>();
            }

            internal Result(List<Line> points, long freight, long returns, long fuel)
            {
                Status = Decision.Calculated;
                Points = points.AsReadOnly();
                FreightGr = freight;
                ReturnsGr = returns;
                FuelGr = fuel;
                MarginGr = checked(freight + returns - fuel);
            }
        }

        public static Result Calculate(CargoFit.Feature? declared, IReadOnlyList<Rate> rates,
            IReadOnlyList<Receipt> receipts, long fuelMl, long priceGrPerLitre)
        {
            switch (CargoFit.Check(CargoFit.Feature.Pallets, declared).Status)
            {
                case CargoFit.Verdict.Compatible: break;
                case CargoFit.Verdict.Incompatible: return new Result(Decision.Incompatible);
                default: return new Result(Decision.Unknown);
            }

            if (rates == null || receipts == null || fuelMl < 0 || priceGrPerLitre < 0)
                return new Result(Decision.InvalidData);

            var points = new SortedDictionary<string, (Rate Rate, Line Line)>(StringComparer.Ordinal);
            foreach (var rate in rates)
            {
                if (string.IsNullOrWhiteSpace(rate.Id) || rate.PerCopyGr < 0 ||
                    rate.PerReturnPackGr < 0 || points.ContainsKey(rate.Id))
                    return new Result(Decision.InvalidData);
                points.Add(rate.Id, (rate, new Line(rate.Id, 0, 0)));
            }

            try
            {
                checked
                {
                    long freight = 0, returns = 0;
                    foreach (var receipt in receipts)
                    {
                        if (string.IsNullOrWhiteSpace(receipt.Id) || receipt.AcceptedCopies < 0 ||
                            receipt.CollectedReturnPacks < 0 || !points.TryGetValue(receipt.Id, out var point))
                            return new Result(Decision.InvalidData);

                        long delivery = receipt.AcceptedCopies * point.Rate.PerCopyGr;
                        long pickup = receipt.CollectedReturnPacks * point.Rate.PerReturnPackGr;
                        freight += delivery;
                        returns += pickup;
                        points[receipt.Id] = (point.Rate, new Line(receipt.Id,
                            point.Line.FreightGr + delivery, point.Line.ReturnsGr + pickup));
                    }

                    if (points.Count == 0) return new Result(Decision.Infeasible);

                    // Decimal keeps the ml product exact even when it exceeds Int64.
                    long fuel = (long)decimal.Round((decimal)fuelMl * priceGrPerLitre / 1000m,
                        0, MidpointRounding.AwayFromZero);
                    var lines = new List<Line>(points.Count);
                    foreach (var point in points.Values) lines.Add(point.Line);
                    return new Result(lines, freight, returns, fuel);
                }
            }
            catch (OverflowException)
            {
                return new Result(Decision.InvalidData);
            }
        }
    }
}
