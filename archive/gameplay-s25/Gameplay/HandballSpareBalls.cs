using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    /// <summary>
    /// Evaluates detour variants through warehouses that hold enough serviceable handballs
    /// of the requested circumference (mm), accounting for both directed legs, the warehouse
    /// opening window [OpenMinute, CloseMinute), and issue duration.
    /// Among returns arriving on or before deadlineMinute, selects the shortest total distance,
    /// then the earliest return, with remaining ties broken by ordinal warehouse ID.
    /// Distinguishes lack of serviceable stock (<see cref="Status.NoStock"/>) from stock that
    /// cannot be delivered back in time (<see cref="Status.Late"/>).
    /// All times are continuous whole simulation minutes, distances in mm.
    /// </summary>
    public static class HandballSpareBalls
    {
        public readonly struct Leg
        {
            public readonly long DistanceMm;
            public readonly long Minutes;

            public Leg(long distanceMm, long minutes)
            {
                DistanceMm = distanceMm;
                Minutes = minutes;
            }
        }

        public readonly struct BallStock
        {
            public readonly string Id;
            public readonly long CircumferenceMm;
            public readonly long Count;
            public readonly bool Serviceable;

            public BallStock(string id, long circumferenceMm, long count, bool serviceable)
            {
                Id = id;
                CircumferenceMm = circumferenceMm;
                Count = count;
                Serviceable = serviceable;
            }
        }

        public sealed class Warehouse
        {
            public string Id;
            public long OpenMinute;
            public long CloseMinute;
            public long IssueMinutes;
            public Leg ToWarehouse;
            public Leg FromWarehouse;
            public IReadOnlyList<BallStock> Stock;
        }

        public enum Status
        {
            Unknown,
            Incompatible,
            InvalidData,
            NoStock,
            Late,
            Selected
        }

        public enum VariantStatus
        {
            Eligible,
            Selected,
            InsufficientStock,
            WindowClosed,
            Late
        }

        public readonly struct Variant : IEquatable<Variant>
        {
            public readonly string WarehouseId;
            public readonly VariantStatus Status;
            public readonly long ServiceableStock;
            public readonly long DamagedStock;
            public readonly long TotalDistanceMm;
            public readonly long ArrivalMinute;
            public readonly long WaitMinutes;
            public readonly long IssueStartMinute;
            public readonly long DepartureMinute;
            public readonly long ReturnMinute;

            internal Variant(
                string warehouseId,
                VariantStatus status,
                long serviceableStock,
                long damagedStock,
                long totalDistanceMm,
                long arrivalMinute,
                long waitMinutes,
                long issueStartMinute,
                long departureMinute,
                long returnMinute)
            {
                WarehouseId = warehouseId;
                Status = status;
                ServiceableStock = serviceableStock;
                DamagedStock = damagedStock;
                TotalDistanceMm = totalDistanceMm;
                ArrivalMinute = arrivalMinute;
                WaitMinutes = waitMinutes;
                IssueStartMinute = issueStartMinute;
                DepartureMinute = departureMinute;
                ReturnMinute = returnMinute;
            }

            internal Variant WithStatus(VariantStatus status) =>
                new Variant(
                    WarehouseId,
                    status,
                    ServiceableStock,
                    DamagedStock,
                    TotalDistanceMm,
                    ArrivalMinute,
                    WaitMinutes,
                    IssueStartMinute,
                    DepartureMinute,
                    ReturnMinute);

            internal bool Beats(Variant other)
            {
                if (TotalDistanceMm != other.TotalDistanceMm)
                    return TotalDistanceMm < other.TotalDistanceMm;
                if (ReturnMinute != other.ReturnMinute)
                    return ReturnMinute < other.ReturnMinute;
                return string.CompareOrdinal(WarehouseId, other.WarehouseId) < 0;
            }

            public bool Equals(Variant other) =>
                string.Equals(WarehouseId, other.WarehouseId, StringComparison.Ordinal) &&
                Status == other.Status &&
                ServiceableStock == other.ServiceableStock &&
                DamagedStock == other.DamagedStock &&
                TotalDistanceMm == other.TotalDistanceMm &&
                ArrivalMinute == other.ArrivalMinute &&
                WaitMinutes == other.WaitMinutes &&
                IssueStartMinute == other.IssueStartMinute &&
                DepartureMinute == other.DepartureMinute &&
                ReturnMinute == other.ReturnMinute;

            public override bool Equals(object obj) => obj is Variant other && Equals(other);

            public override int GetHashCode()
            {
                unchecked
                {
                    int hash = 17;
                    hash = hash * 31 + (WarehouseId == null ? 0 : StringComparer.Ordinal.GetHashCode(WarehouseId));
                    hash = hash * 31 + (int)Status;
                    hash = hash * 31 + ServiceableStock.GetHashCode();
                    hash = hash * 31 + DamagedStock.GetHashCode();
                    hash = hash * 31 + TotalDistanceMm.GetHashCode();
                    hash = hash * 31 + ArrivalMinute.GetHashCode();
                    hash = hash * 31 + WaitMinutes.GetHashCode();
                    hash = hash * 31 + IssueStartMinute.GetHashCode();
                    hash = hash * 31 + DepartureMinute.GetHashCode();
                    hash = hash * 31 + ReturnMinute.GetHashCode();
                    return hash;
                }
            }

            public override string ToString() =>
                $"Variant({WarehouseId}, {Status}, dist={TotalDistanceMm}mm, " +
                $"arr={ArrivalMinute}, wait={WaitMinutes}, issue={IssueStartMinute}-{DepartureMinute}, " +
                $"ret={ReturnMinute}, ok={ServiceableStock}, dmg={DamagedStock})";
        }

        public sealed class Result
        {
            public readonly Status State;
            public readonly CargoFit.Verdict Verdict;
            public readonly IReadOnlyList<CargoFit.Feature> MissingFeatures;
            public readonly Variant? Selection;
            public readonly IReadOnlyList<Variant> Evaluations;

            internal Result(
                Status state,
                CargoFit.Verdict verdict,
                IReadOnlyList<CargoFit.Feature> missingFeatures,
                Variant? selection,
                List<Variant> evaluations)
            {
                State = state;
                Verdict = verdict;
                MissingFeatures = missingFeatures ?? Array.Empty<CargoFit.Feature>();
                Selection = selection;
                Evaluations = evaluations == null
                    ? Array.Empty<Variant>()
                    : evaluations.AsReadOnly();
            }

            public bool HasResult =>
                State == Status.Selected || State == Status.NoStock || State == Status.Late;

            public bool HasSelection =>
                State == Status.Selected && Selection.HasValue;
        }

        private static bool IsValidId(string id) =>
            !string.IsNullOrWhiteSpace(id) && string.Equals(id, id.Trim(), StringComparison.Ordinal);

        private static Result Blocked(
            CargoFit.Verdict verdict,
            IReadOnlyList<CargoFit.Feature> missing)
        {
            Status state = verdict == CargoFit.Verdict.Incompatible
                ? Status.Incompatible
                : Status.Unknown;
            return new Result(state, verdict, missing, null, null);
        }

        private static Result Invalid(
            CargoFit.Verdict verdict,
            IReadOnlyList<CargoFit.Feature> missing) =>
            new Result(Status.InvalidData, verdict, missing, null, null);

        /// <summary>
        /// Calls <see cref="CargoFit.Check"/> for pallets before any validation or routing.
        /// Unknown or Incompatible returns the verdict without a result.
        /// Invalid identifiers, duplicate IDs, negative distances/times/counts, non-positive
        /// circumference/demand, empty/inverted windows [OpenMinute, CloseMinute), deadline
        /// earlier than startMinute, or arithmetic overflow return <see cref="Status.InvalidData"/>.
        /// Input collections are never mutated. Remaining ties resolve by ordinal ID.
        /// </summary>
        public static Result Plan(
            CargoFit.Feature? declared,
            long requestedCircumferenceMm,
            long requiredCount,
            long startMinute,
            long deadlineMinute,
            IReadOnlyList<Warehouse> warehouses)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return Blocked(fit.Status, fit.Missing);

            if (requestedCircumferenceMm <= 0L ||
                requiredCount <= 0L ||
                startMinute < 0L ||
                deadlineMinute < startMinute ||
                warehouses == null)
                return Invalid(fit.Status, fit.Missing);

            var warehouseIds = new HashSet<string>(StringComparer.Ordinal);
            var stockIds = new HashSet<string>(StringComparer.Ordinal);
            var evaluations = new List<Variant>(warehouses.Count);
            bool anyWarehouseWithStock = false;
            Variant? best = null;

            for (int i = 0; i < warehouses.Count; i++)
            {
                Warehouse warehouse = warehouses[i];
                if (warehouse == null ||
                    !IsValidId(warehouse.Id) ||
                    !warehouseIds.Add(warehouse.Id) ||
                    warehouse.OpenMinute < 0L ||
                    warehouse.CloseMinute <= warehouse.OpenMinute ||
                    warehouse.IssueMinutes < 0L ||
                    warehouse.ToWarehouse.DistanceMm < 0L ||
                    warehouse.ToWarehouse.Minutes < 0L ||
                    warehouse.FromWarehouse.DistanceMm < 0L ||
                    warehouse.FromWarehouse.Minutes < 0L ||
                    warehouse.Stock == null)
                    return Invalid(fit.Status, fit.Missing);

                stockIds.Clear();
                long serviceableStock = 0L;
                long damagedStock = 0L;
                long totalDistanceMm;
                long arrivalMinute;
                long issueStartMinute;
                long waitMinutes;
                long departureMinute;
                long returnMinute;

                try
                {
                    checked
                    {
                        for (int s = 0; s < warehouse.Stock.Count; s++)
                        {
                            BallStock entry = warehouse.Stock[s];
                            if (!IsValidId(entry.Id) ||
                                !stockIds.Add(entry.Id) ||
                                entry.CircumferenceMm <= 0L ||
                                entry.Count < 0L)
                                return Invalid(fit.Status, fit.Missing);

                            if (entry.CircumferenceMm == requestedCircumferenceMm)
                            {
                                if (entry.Serviceable)
                                    serviceableStock += entry.Count;
                                else
                                    damagedStock += entry.Count;
                            }
                        }

                        totalDistanceMm = warehouse.ToWarehouse.DistanceMm + warehouse.FromWarehouse.DistanceMm;
                        arrivalMinute = startMinute + warehouse.ToWarehouse.Minutes;
                        issueStartMinute = arrivalMinute > warehouse.OpenMinute
                            ? arrivalMinute
                            : warehouse.OpenMinute;
                        waitMinutes = issueStartMinute - arrivalMinute;
                        departureMinute = issueStartMinute + warehouse.IssueMinutes;
                        returnMinute = departureMinute + warehouse.FromWarehouse.Minutes;
                    }
                }
                catch (OverflowException)
                {
                    return Invalid(fit.Status, fit.Missing);
                }

                VariantStatus variantStatus;
                if (serviceableStock < requiredCount)
                {
                    variantStatus = VariantStatus.InsufficientStock;
                }
                else
                {
                    anyWarehouseWithStock = true;
                    // Service occupies [issueStartMinute, departureMinute) within [OpenMinute, CloseMinute).
                    // Return deadline is inclusive (returnMinute <= deadlineMinute).
                    if (issueStartMinute >= warehouse.CloseMinute ||
                        departureMinute > warehouse.CloseMinute)
                    {
                        variantStatus = VariantStatus.WindowClosed;
                    }
                    else if (returnMinute > deadlineMinute)
                    {
                        variantStatus = VariantStatus.Late;
                    }
                    else
                    {
                        variantStatus = VariantStatus.Eligible;
                    }
                }

                var variant = new Variant(
                    warehouse.Id,
                    variantStatus,
                    serviceableStock,
                    damagedStock,
                    totalDistanceMm,
                    arrivalMinute,
                    waitMinutes,
                    issueStartMinute,
                    departureMinute,
                    returnMinute);

                if (variantStatus == VariantStatus.Eligible &&
                    (!best.HasValue || variant.Beats(best.Value)))
                    best = variant;

                evaluations.Add(variant);
            }

            if (best.HasValue)
            {
                Variant selected = best.Value.WithStatus(VariantStatus.Selected);
                for (int i = 0; i < evaluations.Count; i++)
                {
                    if (string.Equals(evaluations[i].WarehouseId, selected.WarehouseId, StringComparison.Ordinal))
                    {
                        evaluations[i] = selected;
                        break;
                    }
                }

                evaluations.Sort((a, b) => string.CompareOrdinal(a.WarehouseId, b.WarehouseId));
                return new Result(Status.Selected, fit.Status, fit.Missing, selected, evaluations);
            }

            evaluations.Sort((a, b) => string.CompareOrdinal(a.WarehouseId, b.WarehouseId));
            Status outcome = anyWarehouseWithStock ? Status.Late : Status.NoStock;
            return new Result(outcome, fit.Status, fit.Missing, null, evaluations);
        }
    }
}
