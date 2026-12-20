using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class MarketMugPeak
    {
        public enum Outcome
        {
            FitBlocked,
            InvalidData,
            Infeasible,
            Evaluated
        }

        public readonly struct StockLine
        {
            public readonly string SizeId;
            public readonly long Quantity;

            public StockLine(string sizeId, long quantity)
            {
                SizeId = sizeId;
                Quantity = quantity;
            }
        }

        public readonly struct Stall
        {
            public readonly string Id;
            public readonly IReadOnlyList<StockLine> Stock;

            public Stall(string id, IReadOnlyList<StockLine> stock)
            {
                Id = id;
                Stock = stock;
            }
        }

        public readonly struct Reservation
        {
            public readonly string Id;
            public readonly string StallId;
            public readonly string SizeId;
            public readonly long IssueMinute;
            public readonly long ReturnMinute;
            public readonly long Count;

            public Reservation(string id, string stallId, string sizeId,
                long issueMinute, long returnMinute, long count)
            {
                Id = id;
                StallId = stallId;
                SizeId = sizeId;
                IssueMinute = issueMinute;
                ReturnMinute = returnMinute;
                Count = count;
            }
        }

        public sealed class SizePeak
        {
            public string SizeId { get; }
            public long Stock { get; }
            public long Peak { get; }
            public long PeakMinute { get; }
            public long ExtraSpare { get; }

            internal SizePeak(string sizeId, long stock, long peak, long peakMinute, long extraSpare)
            {
                SizeId = sizeId;
                Stock = stock;
                Peak = peak;
                PeakMinute = peakMinute;
                ExtraSpare = extraSpare;
            }
        }

        public sealed class StallPeak
        {
            public string StallId { get; }
            public IReadOnlyList<SizePeak> Sizes { get; }

            internal StallPeak(string stallId, List<SizePeak> sizes)
            {
                StallId = stallId;
                Sizes = sizes.AsReadOnly();
            }
        }

        public sealed class Report
        {
            public IReadOnlyList<StallPeak> Stalls { get; }
            public long TotalExtraSpare { get; }

            internal Report(List<StallPeak> stalls, long totalExtraSpare)
            {
                Stalls = stalls.AsReadOnly();
                TotalExtraSpare = totalExtraSpare;
            }
        }

        public sealed class Result
        {
            public CargoFit.Verdict FitStatus { get; }
            public IReadOnlyList<CargoFit.Feature> MissingFeatures { get; }
            public Outcome Status { get; }
            public string Error { get; }
            public Report Output { get; }

            internal Result(CargoFit.Verdict fitStatus, IReadOnlyList<CargoFit.Feature> missingFeatures,
                Outcome status, string error, Report output)
            {
                FitStatus = fitStatus;
                MissingFeatures = missingFeatures ?? Array.Empty<CargoFit.Feature>();
                Status = status;
                Error = error;
                Output = output;
            }
        }

        private struct MugEvent
        {
            public long Minute;
            public long Delta;
            public int Index;
        }

        // Computes, per market stall and thermal mug size, the peak of concurrently borrowed
        // mugs across reservations using half-open intervals [IssueMinute, ReturnMinute) in
        // continuous simulation minutes. Events are processed chronologically; at the same
        // minute all returns are booked before issues, and same-minute same-kind events keep
        // input order. ExtraSpare is max(0, Peak - Stock). CargoFit.Check(Pallets, declared)
        // runs before any input validation; Unknown and Incompatible return FitBlocked with
        // Output = null. Invalid IDs, references, ranges, or arithmetic overflows return
        // InvalidData; an empty rental window (ReturnMinute <= IssueMinute) returns Infeasible.
        // Output stalls and sizes are ordered by ordinal ID. Input collections are never mutated.
        public static Result Evaluate(
            CargoFit.Feature? declared,
            IReadOnlyList<Stall> stalls,
            IReadOnlyList<Reservation> reservations)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return new Result(fit.Status, fit.Missing, Outcome.FitBlocked, null, null);

            if (stalls == null)
                return Invalid("Stalls collection is null.");
            if (reservations == null)
                return Invalid("Reservations collection is null.");

            var stockByStall = new Dictionary<string, Dictionary<string, long>>(StringComparer.Ordinal);
            for (int i = 0; i < stalls.Count; i++)
            {
                var stall = stalls[i];
                if (!IsValidId(stall.Id))
                    return Invalid($"Stall at index {i} has an invalid ID.");
                if (stockByStall.ContainsKey(stall.Id))
                    return Invalid($"Duplicate stall ID '{stall.Id}'.");
                if (stall.Stock == null || stall.Stock.Count == 0)
                    return Invalid($"Stall '{stall.Id}' must declare at least one stock line.");

                var stock = new Dictionary<string, long>(StringComparer.Ordinal);
                for (int j = 0; j < stall.Stock.Count; j++)
                {
                    var line = stall.Stock[j];
                    if (!IsValidId(line.SizeId))
                        return Invalid($"Stall '{stall.Id}' stock line at index {j} has an invalid size ID.");
                    if (stock.ContainsKey(line.SizeId))
                        return Invalid($"Stall '{stall.Id}' has duplicate size ID '{line.SizeId}'.");
                    if (line.Quantity < 0)
                        return Invalid($"Stall '{stall.Id}' size '{line.SizeId}' has negative stock {line.Quantity}.");
                    stock.Add(line.SizeId, line.Quantity);
                }

                stockByStall.Add(stall.Id, stock);
            }

            var reservationIds = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < reservations.Count; i++)
            {
                var reservation = reservations[i];
                if (!IsValidId(reservation.Id))
                    return Invalid($"Reservation at index {i} has an invalid ID.");
                if (!reservationIds.Add(reservation.Id))
                    return Invalid($"Duplicate reservation ID '{reservation.Id}'.");
                if (!IsValidId(reservation.StallId) || !stockByStall.TryGetValue(reservation.StallId, out var stock))
                    return Invalid($"Reservation '{reservation.Id}' references unknown stall ID '{reservation.StallId}'.");
                if (!IsValidId(reservation.SizeId) || !stock.ContainsKey(reservation.SizeId))
                    return Invalid($"Reservation '{reservation.Id}' references unknown size '{reservation.SizeId}' for stall '{reservation.StallId}'.");
                if (reservation.IssueMinute < 0)
                    return Invalid($"Reservation '{reservation.Id}' has negative issue minute {reservation.IssueMinute}.");
                if (reservation.ReturnMinute < 0)
                    return Invalid($"Reservation '{reservation.Id}' has negative return minute {reservation.ReturnMinute}.");
                if (reservation.Count <= 0)
                    return Invalid($"Reservation '{reservation.Id}' must borrow a positive count.");
            }

            for (int i = 0; i < reservations.Count; i++)
            {
                var reservation = reservations[i];
                if (reservation.ReturnMinute <= reservation.IssueMinute)
                    return new Result(fit.Status, Array.Empty<CargoFit.Feature>(), Outcome.Infeasible,
                        $"Reservation '{reservation.Id}' has an empty rental window " +
                        $"[{reservation.IssueMinute}, {reservation.ReturnMinute}).", null);
            }

            var eventsByStall = new Dictionary<string, Dictionary<string, List<MugEvent>>>(StringComparer.Ordinal);
            foreach (var pair in stockByStall)
            {
                var bySize = new Dictionary<string, List<MugEvent>>(StringComparer.Ordinal);
                foreach (var size in pair.Value.Keys)
                    bySize.Add(size, new List<MugEvent>());
                eventsByStall.Add(pair.Key, bySize);
            }

            for (int i = 0; i < reservations.Count; i++)
            {
                var reservation = reservations[i];
                var events = eventsByStall[reservation.StallId][reservation.SizeId];
                // Count > 0 guarantees -reservation.Count fits in long without overflow.
                events.Add(new MugEvent { Minute = reservation.IssueMinute, Delta = reservation.Count, Index = i });
                events.Add(new MugEvent { Minute = reservation.ReturnMinute, Delta = -reservation.Count, Index = i });
            }

            var stallPeaks = new List<StallPeak>(eventsByStall.Count);
            long totalExtra = 0L;
            foreach (var stallPair in eventsByStall)
            {
                var sizePeaks = new List<SizePeak>(stallPair.Value.Count);
                foreach (var sizePair in stallPair.Value)
                {
                    var sorted = sizePair.Value.ToArray();
                    Array.Sort(sorted, CompareEvents);

                    long current = 0L;
                    long peak = 0L;
                    long peakMinute = 0L;
                    for (int k = 0; k < sorted.Length; k++)
                    {
                        var mugEvent = sorted[k];
                        if (!TryAdd(current, mugEvent.Delta, out current))
                            return Invalid(
                                $"Arithmetic overflow computing concurrent mug count for stall '{stallPair.Key}', " +
                                $"size '{sizePair.Key}' at minute {mugEvent.Minute}.");

                        if (current > peak)
                        {
                            peak = current;
                            peakMinute = mugEvent.Minute;
                        }
                    }

                    long stock = stockByStall[stallPair.Key][sizePair.Key];
                    long extra = peak > stock ? peak - stock : 0L;
                    if (!TryAdd(totalExtra, extra, out totalExtra))
                        return Invalid("Arithmetic overflow computing total extra spare mugs.");

                    sizePeaks.Add(new SizePeak(sizePair.Key, stock, peak, peakMinute, extra));
                }

                sizePeaks.Sort((a, b) => string.CompareOrdinal(a.SizeId, b.SizeId));
                stallPeaks.Add(new StallPeak(stallPair.Key, sizePeaks));
            }

            stallPeaks.Sort((a, b) => string.CompareOrdinal(a.StallId, b.StallId));
            return new Result(fit.Status, Array.Empty<CargoFit.Feature>(), Outcome.Evaluated, null,
                new Report(stallPeaks, totalExtra));
        }

        private static int CompareEvents(MugEvent a, MugEvent b)
        {
            int time = a.Minute.CompareTo(b.Minute);
            if (time != 0)
                return time;
            // Return (negative delta) is booked before issue within the same minute.
            int kind = (a.Delta < 0 ? 0 : 1).CompareTo(b.Delta < 0 ? 0 : 1);
            if (kind != 0)
                return kind;
            return a.Index.CompareTo(b.Index);
        }

        private static bool TryAdd(long a, long b, out long sum)
        {
            if (b > 0 && a > long.MaxValue - b)
            {
                sum = 0L;
                return false;
            }
            if (b < 0 && a < long.MinValue - b)
            {
                sum = 0L;
                return false;
            }

            sum = a + b;
            return true;
        }

        private static bool IsValidId(string id)
        {
            return !string.IsNullOrWhiteSpace(id) &&
                   string.Equals(id, id.Trim(), StringComparison.Ordinal);
        }

        private static Result Invalid(string error)
        {
            return new Result(CargoFit.Verdict.Compatible, Array.Empty<CargoFit.Feature>(),
                Outcome.InvalidData, error, null);
        }
    }
}
