using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    // PLN, kwoty w groszach. StopId oznacza wizytę, także przy powrocie do tego samego klienta.
    public static class LinenServiceQuote
    {
        public enum Status { CargoBlocked, InvalidData, MissingRate, Quoted }

        public readonly struct Rate
        {
            public readonly string KindId;
            public readonly long UnitGrosz;

            public Rate(string kindId, long unitGrosz)
            {
                KindId = kindId;
                UnitGrosz = unitGrosz;
            }
        }

        public readonly struct Receipt
        {
            public readonly string StopId, KindId;
            public readonly int Accepted, Held;

            public Receipt(string stopId, string kindId, int accepted, int held = 0)
            {
                StopId = stopId;
                KindId = kindId;
                Accepted = accepted;
                Held = held;
            }
        }

        public readonly struct Line
        {
            public readonly Rate Rate;
            public readonly long Pieces, AmountGrosz;

            internal Line(Rate rate, long pieces)
            {
                Rate = rate;
                Pieces = pieces;
                AmountGrosz = checked(pieces * rate.UnitGrosz);
            }
        }

        public sealed class Result
        {
            public CargoFit.Verdict Verdict { get; }
            public Status State { get; }
            public string MissingKindId { get; }
            public IReadOnlyList<Line> Lines { get; } = Array.Empty<Line>();
            public IReadOnlyList<string> ChargedStops { get; } = Array.Empty<string>();
            public long ItemsGrosz { get; }
            public long StopsGrosz { get; }
            public long? TotalGrosz { get; }

            internal Result(CargoFit.Verdict verdict, Status state, string missingKindId = null)
            {
                Verdict = verdict;
                State = state;
                MissingKindId = missingKindId;
            }

            internal Result(List<Line> lines, SortedSet<string> stops, long items, long fee)
                : this(CargoFit.Verdict.Compatible, Status.Quoted)
            {
                ItemsGrosz = items;
                StopsGrosz = checked(stops.Count * fee);
                TotalGrosz = checked(items + StopsGrosz);
                Lines = lines.AsReadOnly();
                ChargedStops = new List<string>(stops).AsReadOnly();
            }
        }

        public static Result Calculate(CargoFit.Feature? declared, IReadOnlyList<Rate> rates,
            IReadOnlyList<Receipt> receipts, long stopFeeGrosz)
        {
            var verdict = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (verdict != CargoFit.Verdict.Compatible)
                return new Result(verdict, Status.CargoBlocked);

            Result Invalid() => new Result(verdict, Status.InvalidData);
            if (rates == null || receipts == null || stopFeeGrosz < 0) return Invalid();

            var prices = new Dictionary<string, Rate>(StringComparer.Ordinal);
            foreach (var rate in rates)
            {
                if (string.IsNullOrWhiteSpace(rate.KindId) || rate.UnitGrosz < 0 ||
                    !prices.TryAdd(rate.KindId, rate)) return Invalid();
            }

            var counts = new SortedDictionary<string, long>(StringComparer.Ordinal);
            var stops = new SortedSet<string>(StringComparer.Ordinal);
            foreach (var receipt in receipts)
            {
                if (string.IsNullOrWhiteSpace(receipt.StopId) || string.IsNullOrWhiteSpace(receipt.KindId) ||
                    receipt.Accepted < 0 || receipt.Held < 0) return Invalid();
                if (receipt.Accepted == 0) continue;

                stops.Add(receipt.StopId);
                counts.TryGetValue(receipt.KindId, out long previous);
                // Maksymalnie int.MaxValue wpisów po int.MaxValue sztuk mieści się w long.
                counts[receipt.KindId] = previous + receipt.Accepted;
            }

            foreach (string kind in counts.Keys)
                if (!prices.ContainsKey(kind)) return new Result(verdict, Status.MissingRate, kind);

            try
            {
                var lines = new List<Line>(counts.Count);
                long items = 0;
                foreach (var pair in counts)
                {
                    var line = new Line(prices[pair.Key], pair.Value);
                    items = checked(items + line.AmountGrosz);
                    lines.Add(line);
                }
                return new Result(lines, stops, items, stopFeeGrosz);
            }
            catch (OverflowException)
            {
                return Invalid();
            }
        }
    }
}
