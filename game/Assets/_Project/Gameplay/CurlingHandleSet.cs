using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    /// <summary>
    /// Assembles complete curling handle sets (left and right handle in two colors)
    /// per mounting standard from available boxes for each sheet, reporting the
    /// maximum complete sets possible and leftovers of every handle type.
    /// </summary>
    public static class CurlingHandleSet
    {
        public enum HandleSide
        {
            Left,
            Right
        }

        public enum Outcome
        {
            Unknown,
            Incompatible,
            InvalidData,
            Infeasible,
            Complete
        }

        public readonly struct MountingStandard
        {
            public readonly string Id;
            public readonly string ColorA;
            public readonly string ColorB;

            public MountingStandard(string id, string colorA, string colorB)
            {
                Id = id;
                ColorA = colorA;
                ColorB = colorB;
            }
        }

        public readonly struct HandleBox
        {
            public readonly string Id;
            public readonly string StandardId;
            public readonly long LeftColorA;
            public readonly long RightColorA;
            public readonly long LeftColorB;
            public readonly long RightColorB;

            public HandleBox(
                string id,
                string standardId,
                long leftColorA,
                long rightColorA,
                long leftColorB,
                long rightColorB)
            {
                Id = id;
                StandardId = standardId;
                LeftColorA = leftColorA;
                RightColorA = rightColorA;
                LeftColorB = leftColorB;
                RightColorB = rightColorB;
            }
        }

        public readonly struct SheetRequest
        {
            public readonly string Id;
            public readonly string StandardId;
            public readonly long RequiredSets;

            public SheetRequest(string id, string standardId, long requiredSets)
            {
                Id = id;
                StandardId = standardId;
                RequiredSets = requiredSets;
            }
        }

        public readonly struct HandleCounts : IEquatable<HandleCounts>
        {
            public readonly long LeftColorA;
            public readonly long RightColorA;
            public readonly long LeftColorB;
            public readonly long RightColorB;

            public HandleCounts(long leftColorA, long rightColorA, long leftColorB, long rightColorB)
            {
                LeftColorA = leftColorA;
                RightColorA = rightColorA;
                LeftColorB = leftColorB;
                RightColorB = rightColorB;
            }

            public long MinSetCount()
            {
                long minA = LeftColorA < RightColorA ? LeftColorA : RightColorA;
                long minB = LeftColorB < RightColorB ? LeftColorB : RightColorB;
                return minA < minB ? minA : minB;
            }

            public bool Equals(HandleCounts other) =>
                LeftColorA == other.LeftColorA &&
                RightColorA == other.RightColorA &&
                LeftColorB == other.LeftColorB &&
                RightColorB == other.RightColorB;

            public override bool Equals(object obj) => obj is HandleCounts other && Equals(other);

            public override int GetHashCode()
            {
                unchecked
                {
                    int hash = LeftColorA.GetHashCode();
                    hash = (hash * 397) ^ RightColorA.GetHashCode();
                    hash = (hash * 397) ^ LeftColorB.GetHashCode();
                    hash = (hash * 397) ^ RightColorB.GetHashCode();
                    return hash;
                }
            }

            public override string ToString() =>
                $"({LeftColorA}, {RightColorA}, {LeftColorB}, {RightColorB})";
        }

        public readonly struct TypeBalance
        {
            public readonly string Color;
            public readonly HandleSide Side;
            public readonly long Available;
            public readonly long RemainingAfterMax;
            public readonly long RemainingAfterAllocation;

            internal TypeBalance(
                string color,
                HandleSide side,
                long available,
                long remainingAfterMax,
                long remainingAfterAllocation)
            {
                Color = color;
                Side = side;
                Available = available;
                RemainingAfterMax = remainingAfterMax;
                RemainingAfterAllocation = remainingAfterAllocation;
            }
        }

        public sealed class SheetResult
        {
            public string SheetId { get; }
            public string StandardId { get; }
            public long RequiredSets { get; }
            public long AssignedSets { get; }
            public long MissingSets { get; }
            public bool Fulfilled => MissingSets == 0L;

            internal SheetResult(
                string sheetId,
                string standardId,
                long requiredSets,
                long assignedSets,
                long missingSets)
            {
                SheetId = sheetId;
                StandardId = standardId;
                RequiredSets = requiredSets;
                AssignedSets = assignedSets;
                MissingSets = missingSets;
            }
        }

        public sealed class StandardResult
        {
            public string StandardId { get; }
            public string ColorA { get; }
            public string ColorB { get; }
            public int BoxCount { get; }
            public HandleCounts Available { get; }
            public long MaxCompleteSets { get; }
            public HandleCounts RemainingAfterMax { get; }
            public long RequiredSets { get; }
            public long AssignedSets { get; }
            public long MissingSets { get; }
            public long UnassignedCompleteSets { get; }
            public HandleCounts RemainingAfterAllocation { get; }
            public IReadOnlyList<TypeBalance> ByType { get; }

            internal StandardResult(
                string standardId,
                string colorA,
                string colorB,
                int boxCount,
                HandleCounts available,
                long maxCompleteSets,
                HandleCounts remainingAfterMax,
                long requiredSets,
                long assignedSets,
                long missingSets,
                long unassignedCompleteSets,
                HandleCounts remainingAfterAllocation,
                List<TypeBalance> byType)
            {
                StandardId = standardId;
                ColorA = colorA;
                ColorB = colorB;
                BoxCount = boxCount;
                Available = available;
                MaxCompleteSets = maxCompleteSets;
                RemainingAfterMax = remainingAfterMax;
                RequiredSets = requiredSets;
                AssignedSets = assignedSets;
                MissingSets = missingSets;
                UnassignedCompleteSets = unassignedCompleteSets;
                RemainingAfterAllocation = remainingAfterAllocation;
                ByType = byType.AsReadOnly();
            }
        }

        public sealed class Report
        {
            public long TotalMaxCompleteSets { get; }
            public long TotalRequiredSets { get; }
            public long TotalAssignedSets { get; }
            public long TotalMissingSets { get; }
            public IReadOnlyList<StandardResult> Standards { get; }
            public IReadOnlyList<SheetResult> Sheets { get; }

            internal Report(
                long totalMaxCompleteSets,
                long totalRequiredSets,
                long totalAssignedSets,
                long totalMissingSets,
                List<StandardResult> standards,
                List<SheetResult> sheets)
            {
                TotalMaxCompleteSets = totalMaxCompleteSets;
                TotalRequiredSets = totalRequiredSets;
                TotalAssignedSets = totalAssignedSets;
                TotalMissingSets = totalMissingSets;
                Standards = standards.AsReadOnly();
                Sheets = sheets.AsReadOnly();
            }
        }

        public sealed class Evaluation
        {
            public CargoFit.Verdict Fit { get; }
            public IReadOnlyList<CargoFit.Feature> MissingFeatures { get; }
            public Outcome Status { get; }
            public Report Output { get; }

            internal Evaluation(
                CargoFit.Verdict fit,
                IReadOnlyList<CargoFit.Feature> missingFeatures,
                Outcome status,
                Report output)
            {
                Fit = fit;
                MissingFeatures = missingFeatures ?? Array.Empty<CargoFit.Feature>();
                Status = status;
                Output = output;
            }
        }

        private sealed class StandardBucket
        {
            public readonly MountingStandard Standard;
            public int BoxCount;
            public long LeftColorA;
            public long RightColorA;
            public long LeftColorB;
            public long RightColorB;
            public long RequiredSets;
            public long RemainingCompleteSets;
            public long AssignedSets;
            public long MissingSets;

            public StandardBucket(MountingStandard standard)
            {
                Standard = standard;
            }
        }

        /// <summary>
        /// Checks <see cref="CargoFit.Check"/> for pallets before validating or reading inputs.
        /// Unknown or Incompatible returns the verdict without a computed report.
        /// Invalid identifiers, duplicate IDs, unknown standard references, identical colors,
        /// negative counts, or long overflows return <see cref="Outcome.InvalidData"/> without output.
        /// Valid inventories where at least one sheet lacks required sets return
        /// <see cref="Outcome.Infeasible"/> with the maximum achievable sets and leftovers.
        /// Boxes of the same standard are pooled without loss; sheets are fulfilled in input order.
        /// Input collections are never mutated.
        /// </summary>
        public static Evaluation Evaluate(
            CargoFit.Feature? declared,
            IReadOnlyList<MountingStandard> standards,
            IReadOnlyList<HandleBox> boxes,
            IReadOnlyList<SheetRequest> sheets)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
            {
                Outcome blockedStatus = fit.Status == CargoFit.Verdict.Incompatible
                    ? Outcome.Incompatible
                    : Outcome.Unknown;
                return new Evaluation(fit.Status, fit.Missing, blockedStatus, null);
            }

            if (standards == null || boxes == null || sheets == null)
                return Invalid(fit.Status, fit.Missing);

            var buckets = new Dictionary<string, StandardBucket>(StringComparer.Ordinal);
            for (int i = 0; i < standards.Count; i++)
            {
                MountingStandard standard = standards[i];
                if (!IsValidId(standard.Id) ||
                    !IsValidId(standard.ColorA) ||
                    !IsValidId(standard.ColorB))
                    return Invalid(fit.Status, fit.Missing);

                if (string.Equals(standard.ColorA, standard.ColorB, StringComparison.Ordinal))
                    return Invalid(fit.Status, fit.Missing);

                if (buckets.ContainsKey(standard.Id))
                    return Invalid(fit.Status, fit.Missing);

                buckets.Add(standard.Id, new StandardBucket(standard));
            }

            try
            {
                checked
                {
                    var boxIds = new HashSet<string>(StringComparer.Ordinal);
                    for (int i = 0; i < boxes.Count; i++)
                    {
                        HandleBox box = boxes[i];
                        if (!IsValidId(box.Id) || !boxIds.Add(box.Id) || !IsValidId(box.StandardId))
                            return Invalid(fit.Status, fit.Missing);

                        if (box.LeftColorA < 0L || box.RightColorA < 0L ||
                            box.LeftColorB < 0L || box.RightColorB < 0L)
                            return Invalid(fit.Status, fit.Missing);

                        if (!buckets.TryGetValue(box.StandardId, out StandardBucket bucket))
                            return Invalid(fit.Status, fit.Missing);

                        bucket.BoxCount++;
                        bucket.LeftColorA += box.LeftColorA;
                        bucket.RightColorA += box.RightColorA;
                        bucket.LeftColorB += box.LeftColorB;
                        bucket.RightColorB += box.RightColorB;
                    }

                    foreach (StandardBucket bucket in buckets.Values)
                    {
                        var available = new HandleCounts(
                            bucket.LeftColorA,
                            bucket.RightColorA,
                            bucket.LeftColorB,
                            bucket.RightColorB);
                        bucket.RemainingCompleteSets = available.MinSetCount();
                    }

                    var sheetIds = new HashSet<string>(StringComparer.Ordinal);
                    var sheetResults = new List<SheetResult>(sheets.Count);
                    long totalRequiredSets = 0L;
                    long totalAssignedSets = 0L;
                    long totalMissingSets = 0L;

                    for (int i = 0; i < sheets.Count; i++)
                    {
                        SheetRequest sheet = sheets[i];
                        if (!IsValidId(sheet.Id) || !sheetIds.Add(sheet.Id) || !IsValidId(sheet.StandardId))
                            return Invalid(fit.Status, fit.Missing);

                        if (sheet.RequiredSets < 0L)
                            return Invalid(fit.Status, fit.Missing);

                        if (!buckets.TryGetValue(sheet.StandardId, out StandardBucket bucket))
                            return Invalid(fit.Status, fit.Missing);

                        long assigned = sheet.RequiredSets < bucket.RemainingCompleteSets
                            ? sheet.RequiredSets
                            : bucket.RemainingCompleteSets;
                        long missing = sheet.RequiredSets - assigned;

                        bucket.RequiredSets += sheet.RequiredSets;
                        bucket.RemainingCompleteSets -= assigned;
                        bucket.AssignedSets += assigned;
                        bucket.MissingSets += missing;

                        totalRequiredSets += sheet.RequiredSets;
                        totalAssignedSets += assigned;
                        totalMissingSets += missing;

                        sheetResults.Add(new SheetResult(
                            sheet.Id,
                            sheet.StandardId,
                            sheet.RequiredSets,
                            assigned,
                            missing));
                    }

                    var orderedBuckets = new List<StandardBucket>(buckets.Values);
                    orderedBuckets.Sort((a, b) =>
                        string.CompareOrdinal(a.Standard.Id, b.Standard.Id));

                    var standardResults = new List<StandardResult>(orderedBuckets.Count);
                    long totalMaxCompleteSets = 0L;

                    for (int i = 0; i < orderedBuckets.Count; i++)
                    {
                        StandardBucket bucket = orderedBuckets[i];
                        var available = new HandleCounts(
                            bucket.LeftColorA,
                            bucket.RightColorA,
                            bucket.LeftColorB,
                            bucket.RightColorB);
                        long maxSets = available.MinSetCount();
                        var remainingAfterMax = new HandleCounts(
                            available.LeftColorA - maxSets,
                            available.RightColorA - maxSets,
                            available.LeftColorB - maxSets,
                            available.RightColorB - maxSets);
                        var remainingAfterAllocation = new HandleCounts(
                            available.LeftColorA - bucket.AssignedSets,
                            available.RightColorA - bucket.AssignedSets,
                            available.LeftColorB - bucket.AssignedSets,
                            available.RightColorB - bucket.AssignedSets);

                        var byType = new List<TypeBalance>(4)
                        {
                            new TypeBalance(
                                bucket.Standard.ColorA,
                                HandleSide.Left,
                                available.LeftColorA,
                                remainingAfterMax.LeftColorA,
                                remainingAfterAllocation.LeftColorA),
                            new TypeBalance(
                                bucket.Standard.ColorA,
                                HandleSide.Right,
                                available.RightColorA,
                                remainingAfterMax.RightColorA,
                                remainingAfterAllocation.RightColorA),
                            new TypeBalance(
                                bucket.Standard.ColorB,
                                HandleSide.Left,
                                available.LeftColorB,
                                remainingAfterMax.LeftColorB,
                                remainingAfterAllocation.LeftColorB),
                            new TypeBalance(
                                bucket.Standard.ColorB,
                                HandleSide.Right,
                                available.RightColorB,
                                remainingAfterMax.RightColorB,
                                remainingAfterAllocation.RightColorB)
                        };
                        byType.Sort((a, b) =>
                        {
                            int cmp = string.CompareOrdinal(a.Color, b.Color);
                            return cmp != 0 ? cmp : a.Side.CompareTo(b.Side);
                        });

                        totalMaxCompleteSets += maxSets;
                        standardResults.Add(new StandardResult(
                            bucket.Standard.Id,
                            bucket.Standard.ColorA,
                            bucket.Standard.ColorB,
                            bucket.BoxCount,
                            available,
                            maxSets,
                            remainingAfterMax,
                            bucket.RequiredSets,
                            bucket.AssignedSets,
                            bucket.MissingSets,
                            maxSets - bucket.AssignedSets,
                            remainingAfterAllocation,
                            byType));
                    }

                    Outcome status = totalMissingSets == 0L ? Outcome.Complete : Outcome.Infeasible;
                    var report = new Report(
                        totalMaxCompleteSets,
                        totalRequiredSets,
                        totalAssignedSets,
                        totalMissingSets,
                        standardResults,
                        sheetResults);
                    return new Evaluation(fit.Status, fit.Missing, status, report);
                }
            }
            catch (OverflowException)
            {
                return Invalid(fit.Status, fit.Missing);
            }
        }

        private static Evaluation Invalid(CargoFit.Verdict fit, IReadOnlyList<CargoFit.Feature> missing) =>
            new Evaluation(fit, missing, Outcome.InvalidData, null);

        private static bool IsValidId(string value) =>
            !string.IsNullOrWhiteSpace(value) && string.Equals(value, value.Trim(), StringComparison.Ordinal);
    }
}
