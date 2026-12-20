using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class HandballResinPeak
    {
        public enum Outcome
        {
            FitBlocked,
            InvalidData,
            Infeasible,
            Evaluated
        }

        public readonly struct ResinType
        {
            public readonly string Id;
            public readonly long HallStockContainers;

            public ResinType(string id, long hallStockContainers)
            {
                Id = id;
                HallStockContainers = hallStockContainers;
            }
        }

        public readonly struct Reservation
        {
            public readonly string Id;
            public readonly string TeamId;
            public readonly string TypeId;
            public readonly long FromMinute;
            public readonly long ToMinute;
            public readonly long Containers;

            public Reservation(string id, string teamId, string typeId,
                long fromMinute, long toMinute, long containers)
            {
                Id = id;
                TeamId = teamId;
                TypeId = typeId;
                FromMinute = fromMinute;
                ToMinute = toMinute;
                Containers = containers;
            }
        }

        public sealed class TypePeak
        {
            public string TypeId { get; }
            public long HallStock { get; }
            public long Peak { get; }
            public long PeakMinute { get; }
            public long ExtraToDeliver { get; }

            internal TypePeak(string typeId, long hallStock, long peak, long peakMinute, long extraToDeliver)
            {
                TypeId = typeId;
                HallStock = hallStock;
                Peak = peak;
                PeakMinute = peakMinute;
                ExtraToDeliver = extraToDeliver;
            }
        }

        public sealed class Report
        {
            public IReadOnlyList<TypePeak> Types { get; }
            public long TotalExtraToDeliver { get; }

            internal Report(List<TypePeak> types, long totalExtraToDeliver)
            {
                Types = types.AsReadOnly();
                TotalExtraToDeliver = totalExtraToDeliver;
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

        private struct ResinEvent
        {
            public long Minute;
            public long Delta;
            public string Id;
        }

        // Computes, per resin type, the peak of concurrently reserved resin containers from team
        // reservations. Each reservation holds Containers over the half-open window
        // [FromMinute, ToMinute). Events are ordered by minute; within the same minute a return
        // is booked before an issue, and remaining ties resolve by reservation ID ordinal.
        // ExtraToDeliver is the additional reserve to transport beyond the hall stock:
        // max(0, Peak - HallStock). CargoFit is checked before any input validation; Unknown and
        // Incompatible return FitBlocked with Output = null. Structural problems return
        // InvalidData; an empty reservation window (ToMinute <= FromMinute) is Infeasible.
        // Output types are ordered by ordinal ID. Counters saturate at long.MaxValue.
        public static Result Evaluate(
            CargoFit.Feature? declared,
            IReadOnlyList<ResinType> types,
            IReadOnlyList<Reservation> reservations)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return new Result(fit.Status, fit.Missing, Outcome.FitBlocked, null, null);

            if (types == null)
                return Invalid("Resin types collection is null.");
            if (reservations == null)
                return Invalid("Reservations collection is null.");

            var stockByType = new Dictionary<string, long>(StringComparer.Ordinal);
            for (int i = 0; i < types.Count; i++)
            {
                var type = types[i];
                if (!IsValidId(type.Id))
                    return Invalid($"Resin type at index {i} has an invalid ID.");
                if (stockByType.ContainsKey(type.Id))
                    return Invalid($"Duplicate resin type ID '{type.Id}'.");
                if (type.HallStockContainers < 0)
                    return Invalid($"Resin type '{type.Id}' has negative hall stock {type.HallStockContainers}.");
                stockByType.Add(type.Id, type.HallStockContainers);
            }

            var reservationIds = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < reservations.Count; i++)
            {
                var reservation = reservations[i];
                if (!IsValidId(reservation.Id))
                    return Invalid($"Reservation at index {i} has an invalid ID.");
                if (!reservationIds.Add(reservation.Id))
                    return Invalid($"Duplicate reservation ID '{reservation.Id}'.");
                if (!IsValidId(reservation.TeamId))
                    return Invalid($"Reservation '{reservation.Id}' has an invalid team ID.");
                if (!IsValidId(reservation.TypeId) || !stockByType.ContainsKey(reservation.TypeId))
                    return Invalid($"Reservation '{reservation.Id}' references unknown resin type '{reservation.TypeId}'.");
                if (reservation.FromMinute < 0)
                    return Invalid($"Reservation '{reservation.Id}' has negative start minute {reservation.FromMinute}.");
                if (reservation.ToMinute < 0)
                    return Invalid($"Reservation '{reservation.Id}' has negative end minute {reservation.ToMinute}.");
                if (reservation.Containers <= 0)
                    return Invalid($"Reservation '{reservation.Id}' must reserve a positive container count.");
            }

            for (int i = 0; i < reservations.Count; i++)
            {
                var reservation = reservations[i];
                if (reservation.ToMinute <= reservation.FromMinute)
                    return new Result(fit.Status, Array.Empty<CargoFit.Feature>(), Outcome.Infeasible,
                        $"Reservation '{reservation.Id}' has an empty reservation window " +
                        $"[{reservation.FromMinute}, {reservation.ToMinute}).", null);
            }

            // Group events per resin type; returns sort before issues within the same minute.
            var eventsByType = new Dictionary<string, List<ResinEvent>>(StringComparer.Ordinal);
            foreach (var typeId in stockByType.Keys)
                eventsByType.Add(typeId, new List<ResinEvent>());

            for (int i = 0; i < reservations.Count; i++)
            {
                var reservation = reservations[i];
                var events = eventsByType[reservation.TypeId];
                events.Add(new ResinEvent { Minute = reservation.FromMinute, Delta = reservation.Containers, Id = reservation.Id });
                events.Add(new ResinEvent { Minute = reservation.ToMinute, Delta = -reservation.Containers, Id = reservation.Id });
            }

            var typePeaks = new List<TypePeak>();
            long totalExtra = 0;
            foreach (var typePair in eventsByType)
            {
                var events = typePair.Value;
                var sorted = events.ToArray();
                Array.Sort(sorted, CompareEvents);

                long current = 0;
                long peak = 0;
                long peakMinute = 0;
                for (int k = 0; k < sorted.Length; k++)
                {
                    var resinEvent = sorted[k];
                    current = SaturatingAdd(current, resinEvent.Delta);
                    if (current > peak)
                    {
                        peak = current;
                        peakMinute = resinEvent.Minute;
                    }
                }

                long stock = stockByType[typePair.Key];
                long extra = peak > stock ? SaturatingSubtract(peak, stock) : 0L;
                totalExtra = SaturatingAdd(totalExtra, extra);
                typePeaks.Add(new TypePeak(typePair.Key, stock, peak, peakMinute, extra));
            }

            typePeaks.Sort((a, b) => string.CompareOrdinal(a.TypeId, b.TypeId));
            return new Result(fit.Status, Array.Empty<CargoFit.Feature>(), Outcome.Evaluated, null,
                new Report(typePeaks, totalExtra));
        }

        private static int CompareEvents(ResinEvent a, ResinEvent b)
        {
            int time = a.Minute.CompareTo(b.Minute);
            if (time != 0)
                return time;
            // Return (negative delta) is booked before issue within the same minute.
            int kind = (a.Delta < 0 ? 0 : 1).CompareTo(b.Delta < 0 ? 0 : 1);
            if (kind != 0)
                return kind;
            return string.CompareOrdinal(a.Id, b.Id);
        }

        private static long SaturatingAdd(long a, long b)
        {
            if (b > 0 && a > long.MaxValue - b)
                return long.MaxValue;
            if (b < 0 && a < long.MinValue - b)
                return long.MinValue;
            return a + b;
        }

        private static long SaturatingSubtract(long a, long b)
        {
            if (b < 0 && a > long.MaxValue + b)
                return long.MaxValue;
            if (b > 0 && a < long.MinValue + b)
                return long.MinValue;
            return a - b;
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
