using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    /// <summary>
    /// B-10312: porównanie wariantów objazdu po zapasowe choinki przez magazyny
    /// posiadające wymaganą klasę wysokości. Czysty C#, jedyna zależność: CargoFit.
    /// Czas w ciągłych minutach symulacji, przedział otwarcia [OpenMinute, CloseMinute),
    /// długości odcinków w milimetrach. Przykładowe parametry scenariusza są WORKING_VALUE.
    /// </summary>
    public static class MarketSpareTrees
    {
        public enum Outcome
        {
            Blocked,
            InvalidData,
            NoStock,
            TooLate,
            OnTime
        }

        public enum VariantStatus
        {
            NoStock,
            MissedWindow,
            Late,
            OnTime
        }

        public readonly struct Leg : IEquatable<Leg>
        {
            public readonly long DistanceMm;
            public readonly long Minutes;

            public Leg(long distanceMm, long minutes)
            {
                DistanceMm = distanceMm;
                Minutes = minutes;
            }

            public bool Equals(Leg other) =>
                DistanceMm == other.DistanceMm && Minutes == other.Minutes;

            public override bool Equals(object obj) => obj is Leg other && Equals(other);

            public override int GetHashCode()
            {
                unchecked
                {
                    return (DistanceMm.GetHashCode() * 397) ^ Minutes.GetHashCode();
                }
            }
        }

        public readonly struct Stock : IEquatable<Stock>
        {
            public readonly string HeightClass;
            public readonly long Count;

            public Stock(string heightClass, long count)
            {
                HeightClass = heightClass;
                Count = count;
            }

            public bool Equals(Stock other) =>
                string.Equals(HeightClass, other.HeightClass, StringComparison.Ordinal) &&
                Count == other.Count;

            public override bool Equals(object obj) => obj is Stock other && Equals(other);

            public override int GetHashCode()
            {
                unchecked
                {
                    int hash = HeightClass == null ? 0 : StringComparer.Ordinal.GetHashCode(HeightClass);
                    return (hash * 397) ^ Count.GetHashCode();
                }
            }
        }

        public sealed class Warehouse
        {
            public string Id { get; }
            public long OpenMinute { get; }
            public long CloseMinute { get; }
            public long IssueMinutes { get; }
            public Leg Outbound { get; }
            public Leg Return { get; }
            public IReadOnlyList<Stock> Stock { get; }

            public Warehouse(
                string id,
                long openMinute,
                long closeMinute,
                long issueMinutes,
                Leg outbound,
                Leg returnLeg,
                IReadOnlyList<Stock> stock)
            {
                Id = id;
                OpenMinute = openMinute;
                CloseMinute = closeMinute;
                IssueMinutes = issueMinutes;
                Outbound = outbound;
                Return = returnLeg;
                Stock = stock;
            }
        }

        public readonly struct Trip : IEquatable<Trip>
        {
            public readonly string WarehouseId;
            public readonly long AvailableCount;
            public readonly long TotalDistanceMm;
            public readonly long ArrivalMinute;
            public readonly long ServiceStartMinute;
            public readonly long WaitMinutes;
            public readonly long IssueEndMinute;
            public readonly long ReturnMinute;

            internal Trip(
                string warehouseId,
                long availableCount,
                long totalDistanceMm,
                long arrivalMinute,
                long serviceStartMinute,
                long waitMinutes,
                long issueEndMinute,
                long returnMinute)
            {
                WarehouseId = warehouseId;
                AvailableCount = availableCount;
                TotalDistanceMm = totalDistanceMm;
                ArrivalMinute = arrivalMinute;
                ServiceStartMinute = serviceStartMinute;
                WaitMinutes = waitMinutes;
                IssueEndMinute = issueEndMinute;
                ReturnMinute = returnMinute;
            }

            public bool Equals(Trip other) =>
                string.Equals(WarehouseId, other.WarehouseId, StringComparison.Ordinal) &&
                AvailableCount == other.AvailableCount &&
                TotalDistanceMm == other.TotalDistanceMm &&
                ArrivalMinute == other.ArrivalMinute &&
                ServiceStartMinute == other.ServiceStartMinute &&
                WaitMinutes == other.WaitMinutes &&
                IssueEndMinute == other.IssueEndMinute &&
                ReturnMinute == other.ReturnMinute;

            public override bool Equals(object obj) => obj is Trip other && Equals(other);

            public override int GetHashCode()
            {
                unchecked
                {
                    int hash = 17;
                    hash = hash * 31 + (WarehouseId == null ? 0 : StringComparer.Ordinal.GetHashCode(WarehouseId));
                    hash = hash * 31 + AvailableCount.GetHashCode();
                    hash = hash * 31 + TotalDistanceMm.GetHashCode();
                    hash = hash * 31 + ArrivalMinute.GetHashCode();
                    hash = hash * 31 + ServiceStartMinute.GetHashCode();
                    hash = hash * 31 + WaitMinutes.GetHashCode();
                    hash = hash * 31 + IssueEndMinute.GetHashCode();
                    hash = hash * 31 + ReturnMinute.GetHashCode();
                    return hash;
                }
            }

            public override string ToString() =>
                $"Trip({WarehouseId}, count={AvailableCount}, dist={TotalDistanceMm}mm, " +
                $"arr={ArrivalMinute}, start={ServiceStartMinute}, wait={WaitMinutes}, " +
                $"issueEnd={IssueEndMinute}, ret={ReturnMinute})";
        }

        public readonly struct Variant : IEquatable<Variant>
        {
            public readonly VariantStatus Status;
            public readonly Trip Details;

            internal Variant(VariantStatus status, Trip details)
            {
                Status = status;
                Details = details;
            }

            public bool Equals(Variant other) =>
                Status == other.Status && Details.Equals(other.Details);

            public override bool Equals(object obj) => obj is Variant other && Equals(other);

            public override int GetHashCode()
            {
                unchecked
                {
                    return ((int)Status * 397) ^ Details.GetHashCode();
                }
            }
        }

        public sealed class Result
        {
            public CargoFit.Verdict Fit { get; }
            public IReadOnlyList<CargoFit.Feature> MissingFeatures { get; }
            public Outcome Status { get; }
            public string ErrorCode { get; }
            public Trip? Best { get; }
            public IReadOnlyList<Variant> Variants { get; }

            public bool HasSelection => Status == Outcome.OnTime && Best.HasValue;

            internal Result(
                CargoFit.Verdict fit,
                IReadOnlyList<CargoFit.Feature> missingFeatures,
                Outcome status,
                string errorCode,
                Trip? best,
                IReadOnlyList<Variant> variants)
            {
                Fit = fit;
                MissingFeatures = missingFeatures ?? Array.Empty<CargoFit.Feature>();
                Status = status;
                ErrorCode = errorCode;
                Best = best;
                Variants = variants ?? Array.Empty<Variant>();
            }
        }

        /// <summary>
        /// Wybiera najkrótszy (w mm) objazd z powrotem do terminu, przy remisie najwcześniejszy
        /// powrót, a pozostałe remisy rozstrzyga po ID magazynu (ordinal).
        /// Bramka CargoFit dla palet wykonywana jest przed walidacją danych wejściowych.
        /// </summary>
        public static Result Plan(
            CargoFit.Feature? declared,
            string requiredHeightClass,
            long requiredCount,
            long startMinute,
            long deadlineMinute,
            IReadOnlyList<Warehouse> warehouses)
        {
            var fitCheck = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fitCheck.Status != CargoFit.Verdict.Compatible)
                return new Result(fitCheck.Status, fitCheck.Missing, Outcome.Blocked, null, null, null);

            if (!IsValidId(requiredHeightClass))
                return Invalid(fitCheck.Status, "invalid_height_class");
            if (requiredCount <= 0)
                return Invalid(fitCheck.Status, "invalid_required_count");
            if (startMinute < 0)
                return Invalid(fitCheck.Status, "invalid_start_minute");
            if (deadlineMinute < startMinute)
                return Invalid(fitCheck.Status, "invalid_deadline_minute");
            if (warehouses == null)
                return Invalid(fitCheck.Status, "warehouses_null");

            var seenWarehouses = new HashSet<string>(StringComparer.Ordinal);
            var availableCounts = new long[warehouses.Count];

            for (int i = 0; i < warehouses.Count; i++)
            {
                var warehouse = warehouses[i];
                if (warehouse == null)
                    return Invalid(fitCheck.Status, "warehouse_null");
                if (!IsValidId(warehouse.Id))
                    return Invalid(fitCheck.Status, "invalid_warehouse_id");
                if (!seenWarehouses.Add(warehouse.Id))
                    return Invalid(fitCheck.Status, "duplicate_warehouse_id");
                if (warehouse.OpenMinute < 0 || warehouse.CloseMinute <= warehouse.OpenMinute)
                    return Invalid(fitCheck.Status, "invalid_opening_window");
                if (warehouse.IssueMinutes < 0)
                    return Invalid(fitCheck.Status, "invalid_issue_minutes");
                if (warehouse.Outbound.DistanceMm < 0 || warehouse.Outbound.Minutes < 0 ||
                    warehouse.Return.DistanceMm < 0 || warehouse.Return.Minutes < 0)
                    return Invalid(fitCheck.Status, "invalid_leg");
                if (warehouse.Stock == null)
                    return Invalid(fitCheck.Status, "warehouse_stock_null");

                var seenClasses = new HashSet<string>(StringComparer.Ordinal);
                long matchedCount = 0;
                for (int j = 0; j < warehouse.Stock.Count; j++)
                {
                    var item = warehouse.Stock[j];
                    if (!IsValidId(item.HeightClass))
                        return Invalid(fitCheck.Status, "invalid_stock_height_class");
                    if (item.Count < 0)
                        return Invalid(fitCheck.Status, "invalid_stock_count");
                    if (!seenClasses.Add(item.HeightClass))
                        return Invalid(fitCheck.Status, "duplicate_stock_class");

                    if (string.Equals(item.HeightClass, requiredHeightClass, StringComparison.Ordinal))
                        matchedCount = item.Count;
                }

                availableCounts[i] = matchedCount;
            }

            var variants = new List<Variant>(warehouses.Count);
            Trip? best = null;
            bool anyStocked = false;

            for (int i = 0; i < warehouses.Count; i++)
            {
                var warehouse = warehouses[i];
                long available = availableCounts[i];

                long totalDistanceMm;
                try
                {
                    totalDistanceMm = checked(warehouse.Outbound.DistanceMm + warehouse.Return.DistanceMm);
                }
                catch (OverflowException)
                {
                    return Invalid(fitCheck.Status, "distance_overflow");
                }

                long arrivalMinute;
                long serviceStartMinute;
                long waitMinutes;
                long issueEndMinute;
                long returnMinute;
                try
                {
                    arrivalMinute = checked(startMinute + warehouse.Outbound.Minutes);
                    serviceStartMinute = Math.Max(arrivalMinute, warehouse.OpenMinute);
                    waitMinutes = checked(serviceStartMinute - arrivalMinute);
                    issueEndMinute = checked(serviceStartMinute + warehouse.IssueMinutes);
                    returnMinute = checked(issueEndMinute + warehouse.Return.Minutes);
                }
                catch (OverflowException)
                {
                    return Invalid(fitCheck.Status, "time_overflow");
                }

                var trip = new Trip(
                    warehouse.Id,
                    available,
                    totalDistanceMm,
                    arrivalMinute,
                    serviceStartMinute,
                    waitMinutes,
                    issueEndMinute,
                    returnMinute);

                if (available < requiredCount)
                {
                    variants.Add(new Variant(VariantStatus.NoStock, trip));
                    continue;
                }

                anyStocked = true;

                // Przedział otwarcia [OpenMinute, CloseMinute): wydanie musi zacząć się przed
                // zamknięciem i zakończyć najpóźniej w chwili zamknięcia.
                if (serviceStartMinute >= warehouse.CloseMinute || issueEndMinute > warehouse.CloseMinute)
                {
                    variants.Add(new Variant(VariantStatus.MissedWindow, trip));
                    continue;
                }

                if (returnMinute > deadlineMinute)
                {
                    variants.Add(new Variant(VariantStatus.Late, trip));
                    continue;
                }

                variants.Add(new Variant(VariantStatus.OnTime, trip));
                if (!best.HasValue || IsBetter(trip, best.Value))
                    best = trip;
            }

            Outcome status = !anyStocked
                ? Outcome.NoStock
                : (best.HasValue ? Outcome.OnTime : Outcome.TooLate);

            return new Result(
                fitCheck.Status,
                Array.Empty<CargoFit.Feature>(),
                status,
                null,
                best,
                variants.AsReadOnly());
        }

        private static Result Invalid(CargoFit.Verdict fit, string errorCode) =>
            new Result(fit, Array.Empty<CargoFit.Feature>(), Outcome.InvalidData, errorCode, null, null);

        private static bool IsBetter(Trip candidate, Trip current)
        {
            if (candidate.TotalDistanceMm != current.TotalDistanceMm)
                return candidate.TotalDistanceMm < current.TotalDistanceMm;
            if (candidate.ReturnMinute != current.ReturnMinute)
                return candidate.ReturnMinute < current.ReturnMinute;
            return string.CompareOrdinal(candidate.WarehouseId, current.WarehouseId) < 0;
        }

        private static bool IsValidId(string value) =>
            !string.IsNullOrWhiteSpace(value) &&
            string.Equals(value, value.Trim(), StringComparison.Ordinal);
    }
}
