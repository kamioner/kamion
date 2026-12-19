using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class FloorballHelmetPeak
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

        public readonly struct Hall
        {
            public readonly string Id;
            public readonly IReadOnlyList<StockLine> Stock;

            public Hall(string id, IReadOnlyList<StockLine> stock)
            {
                Id = id;
                Stock = stock;
            }
        }

        public readonly struct Reservation
        {
            public readonly string Id;
            public readonly string HallId;
            public readonly string SizeId;
            public readonly long IssueMinute;
            public readonly long ReturnMinute;
            public readonly long Count;

            public Reservation(string id, string hallId, string sizeId,
                long issueMinute, long returnMinute, long count)
            {
                Id = id;
                HallId = hallId;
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

        public sealed class HallPeak
        {
            public string HallId { get; }
            public IReadOnlyList<SizePeak> Sizes { get; }

            internal HallPeak(string hallId, List<SizePeak> sizes)
            {
                HallId = hallId;
                Sizes = sizes.AsReadOnly();
            }
        }

        public sealed class Report
        {
            public IReadOnlyList<HallPeak> Halls { get; }
            public long TotalExtraSpare { get; }

            internal Report(List<HallPeak> halls, long totalExtraSpare)
            {
                Halls = halls.AsReadOnly();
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

        private struct HelmetEvent
        {
            public long Minute;
            public long Delta;
            public int Index;
        }

        // Computes, per hall and helmet size, the peak of concurrently rented helmets from group
        // reservations. Each reservation holds Count helmets over the half-open window
        // [IssueMinute, ReturnMinute). Events are ordered by minute; within the same minute a
        // return is booked before an issue, and same-minute same-type events keep input order.
        // ExtraSpare is the additional reserve to transport beyond the hall stock:
        // max(0, Peak - Stock). CargoFit is checked before any input validation; Unknown and
        // Incompatible return FitBlocked with Output = null. Structural problems return
        // InvalidData; an empty rental window (ReturnMinute <= IssueMinute) is Infeasible.
        // Output halls and sizes are ordered by ordinal ID. Counters saturate at long.MaxValue.
        public static Result Evaluate(
            CargoFit.Feature? declared,
            IReadOnlyList<Hall> halls,
            IReadOnlyList<Reservation> reservations)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return new Result(fit.Status, fit.Missing, Outcome.FitBlocked, null, null);

            if (halls == null)
                return Invalid("Halls collection is null.");
            if (reservations == null)
                return Invalid("Reservations collection is null.");

            var stockByHall = new Dictionary<string, Dictionary<string, long>>(StringComparer.Ordinal);
            for (int i = 0; i < halls.Count; i++)
            {
                var hall = halls[i];
                if (!IsValidId(hall.Id))
                    return Invalid($"Hall at index {i} has an invalid ID.");
                if (stockByHall.ContainsKey(hall.Id))
                    return Invalid($"Duplicate hall ID '{hall.Id}'.");
                if (hall.Stock == null || hall.Stock.Count == 0)
                    return Invalid($"Hall '{hall.Id}' must declare at least one stock line.");

                var stock = new Dictionary<string, long>(StringComparer.Ordinal);
                for (int j = 0; j < hall.Stock.Count; j++)
                {
                    var line = hall.Stock[j];
                    if (!IsValidId(line.SizeId))
                        return Invalid($"Hall '{hall.Id}' stock line at index {j} has an invalid size ID.");
                    if (stock.ContainsKey(line.SizeId))
                        return Invalid($"Hall '{hall.Id}' has duplicate size ID '{line.SizeId}'.");
                    if (line.Quantity < 0)
                        return Invalid($"Hall '{hall.Id}' size '{line.SizeId}' has negative stock {line.Quantity}.");
                    stock.Add(line.SizeId, line.Quantity);
                }

                stockByHall.Add(hall.Id, stock);
            }

            var reservationIds = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < reservations.Count; i++)
            {
                var reservation = reservations[i];
                if (!IsValidId(reservation.Id))
                    return Invalid($"Reservation at index {i} has an invalid ID.");
                if (!reservationIds.Add(reservation.Id))
                    return Invalid($"Duplicate reservation ID '{reservation.Id}'.");
                if (!IsValidId(reservation.HallId) || !stockByHall.TryGetValue(reservation.HallId, out var stock))
                    return Invalid($"Reservation '{reservation.Id}' references unknown hall ID '{reservation.HallId}'.");
                if (!IsValidId(reservation.SizeId) || !stock.ContainsKey(reservation.SizeId))
                    return Invalid($"Reservation '{reservation.Id}' references unknown size '{reservation.SizeId}' for hall '{reservation.HallId}'.");
                if (reservation.IssueMinute < 0)
                    return Invalid($"Reservation '{reservation.Id}' has negative issue minute {reservation.IssueMinute}.");
                if (reservation.ReturnMinute < 0)
                    return Invalid($"Reservation '{reservation.Id}' has negative return minute {reservation.ReturnMinute}.");
                if (reservation.Count <= 0)
                    return Invalid($"Reservation '{reservation.Id}' must rent a positive count.");
            }

            for (int i = 0; i < reservations.Count; i++)
            {
                var reservation = reservations[i];
                if (reservation.ReturnMinute <= reservation.IssueMinute)
                    return new Result(fit.Status, Array.Empty<CargoFit.Feature>(), Outcome.Infeasible,
                        $"Reservation '{reservation.Id}' has an empty rental window " +
                        $"[{reservation.IssueMinute}, {reservation.ReturnMinute}).", null);
            }

            // Group events per hall and size; returns sort before issues within the same minute.
            var eventsByHall = new Dictionary<string, Dictionary<string, List<HelmetEvent>>>(StringComparer.Ordinal);
            foreach (var pair in stockByHall)
            {
                var bySize = new Dictionary<string, List<HelmetEvent>>(StringComparer.Ordinal);
                foreach (var size in pair.Value.Keys)
                    bySize.Add(size, new List<HelmetEvent>());
                eventsByHall.Add(pair.Key, bySize);
            }

            for (int i = 0; i < reservations.Count; i++)
            {
                var reservation = reservations[i];
                var events = eventsByHall[reservation.HallId][reservation.SizeId];
                events.Add(new HelmetEvent { Minute = reservation.IssueMinute, Delta = reservation.Count, Index = i });
                events.Add(new HelmetEvent { Minute = reservation.ReturnMinute, Delta = -reservation.Count, Index = i });
            }

            var hallPeaks = new List<HallPeak>();
            long totalExtra = 0;
            foreach (var hallPair in eventsByHall)
            {
                var sizePeaks = new List<SizePeak>();
                foreach (var sizePair in hallPair.Value)
                {
                    var events = sizePair.Value;
                    var sorted = events.ToArray();
                    Array.Sort(sorted, CompareEvents);

                    long current = 0;
                    long peak = 0;
                    long peakMinute = 0;
                    for (int k = 0; k < sorted.Length; k++)
                    {
                        var helmetEvent = sorted[k];
                        current = SaturatingAdd(current, helmetEvent.Delta);
                        if (current > peak)
                        {
                            peak = current;
                            peakMinute = helmetEvent.Minute;
                        }
                    }

                    long stock = stockByHall[hallPair.Key][sizePair.Key];
                    long extra = peak > stock ? peak - stock : 0L;
                    totalExtra = SaturatingAdd(totalExtra, extra);
                    sizePeaks.Add(new SizePeak(sizePair.Key, stock, peak, peakMinute, extra));
                }

                sizePeaks.Sort((a, b) => string.CompareOrdinal(a.SizeId, b.SizeId));
                hallPeaks.Add(new HallPeak(hallPair.Key, sizePeaks));
            }

            hallPeaks.Sort((a, b) => string.CompareOrdinal(a.HallId, b.HallId));
            return new Result(fit.Status, Array.Empty<CargoFit.Feature>(), Outcome.Evaluated, null,
                new Report(hallPeaks, totalExtra));
        }

        private static int CompareEvents(HelmetEvent a, HelmetEvent b)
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

        private static long SaturatingAdd(long a, long b)
        {
            if (b > 0 && a > long.MaxValue - b)
                return long.MaxValue;
            if (b < 0 && a < long.MinValue - b)
                return long.MinValue;
            return a + b;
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
