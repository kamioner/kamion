using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    /// <summary>
    /// Finds the earliest minute when a requested chair count can be gathered
    /// from warehouse stock minus a constant reserve plus batches that finish
    /// cleaning by the given deadline. Batches that become ready in the same
    /// minute are counted together, including on the deadline minute.
    /// Cleaning windows are half-open [CleanStartMinute, CleanEndMinute);
    /// chairs are available from CleanEndMinute. The deadline minute is inclusive.
    /// Units: pieces and a continuous integer simulation-minute axis.
    /// Pure standard-library C# with no other-card dependencies.
    /// </summary>
    public static class EventHireReuse
    {
        public enum Outcome
        {
            Ready = 0,
            NoSolution = 1,
            InvalidData = 2
        }

        public enum ValidationError
        {
            None = 0,
            NullInput = 1,
            InvalidModel = 2,
            DuplicateModelId = 3,
            InvalidStock = 4,
            DuplicateStockModel = 5,
            UnknownStockModel = 6,
            InvalidBatch = 7,
            DuplicateBatchId = 8,
            UnknownBatchModel = 9,
            InvalidRequest = 10,
            ArithmeticOverflow = 11
        }

        public readonly struct ChairModel
        {
            public readonly string Id;
            public readonly long ReserveCount;

            public ChairModel(string id, long reserveCount)
            {
                Id = id;
                ReserveCount = reserveCount;
            }
        }

        public readonly struct StockLine
        {
            public readonly string ModelId;
            public readonly long Quantity;

            public StockLine(string modelId, long quantity)
            {
                ModelId = modelId;
                Quantity = quantity;
            }
        }

        public readonly struct CleaningWindow
        {
            public readonly long StartMinute;
            public readonly long EndMinute;

            public CleaningWindow(long startMinute, long endMinute)
            {
                StartMinute = startMinute;
                EndMinute = endMinute;
            }

            public bool IsValid => StartMinute >= 0L && EndMinute > StartMinute;
        }

        public readonly struct CleanedBatch
        {
            public readonly string Id;
            public readonly string ModelId;
            public readonly long Quantity;
            public readonly CleaningWindow Cleaning;

            public CleanedBatch(string id, string modelId, long quantity, CleaningWindow cleaning)
            {
                Id = id;
                ModelId = modelId;
                Quantity = quantity;
                Cleaning = cleaning;
            }

            public long ReadyMinute => Cleaning.EndMinute;
        }

        public readonly struct Request
        {
            public readonly string ModelId;
            public readonly long RequiredCount;
            public readonly long FromMinute;
            public readonly long DeadlineMinute;

            public Request(string modelId, long requiredCount, long fromMinute, long deadlineMinute)
            {
                ModelId = modelId;
                RequiredCount = requiredCount;
                FromMinute = fromMinute;
                DeadlineMinute = deadlineMinute;
            }
        }

        public readonly struct AppliedBatch
        {
            public readonly string BatchId;
            public readonly long ReadyMinute;
            public readonly long Quantity;
            public readonly long PoolAfter;

            internal AppliedBatch(string batchId, long readyMinute, long quantity, long poolAfter)
            {
                BatchId = batchId;
                ReadyMinute = readyMinute;
                Quantity = quantity;
                PoolAfter = poolAfter;
            }
        }

        public sealed class Result
        {
            public readonly Outcome Status;
            public readonly ValidationError Error;
            public readonly string ErrorDetail;
            public readonly string ModelId;
            public readonly long? EarliestMinute;
            public readonly long StockQuantity;
            public readonly long ReserveCount;
            public readonly long InitialPool;
            public readonly long AvailableAtEarliest;
            public readonly long AvailableAtDeadline;
            public readonly long ShortageAtDeadline;
            public readonly IReadOnlyList<AppliedBatch> AppliedBatches;

            private Result(
                Outcome status,
                ValidationError error,
                string errorDetail,
                string modelId,
                long? earliestMinute,
                long stockQuantity,
                long reserveCount,
                long initialPool,
                long availableAtEarliest,
                long availableAtDeadline,
                long shortageAtDeadline,
                IReadOnlyList<AppliedBatch> appliedBatches)
            {
                Status = status;
                Error = error;
                ErrorDetail = errorDetail;
                ModelId = modelId;
                EarliestMinute = earliestMinute;
                StockQuantity = stockQuantity;
                ReserveCount = reserveCount;
                InitialPool = initialPool;
                AvailableAtEarliest = availableAtEarliest;
                AvailableAtDeadline = availableAtDeadline;
                ShortageAtDeadline = shortageAtDeadline;
                AppliedBatches = appliedBatches;
            }

            internal static Result Ready(
                string modelId,
                long earliestMinute,
                long stockQuantity,
                long reserveCount,
                long initialPool,
                long availableAtEarliest,
                long availableAtDeadline,
                List<AppliedBatch> appliedBatches)
            {
                return new Result(
                    Outcome.Ready,
                    ValidationError.None,
                    null,
                    modelId,
                    earliestMinute,
                    stockQuantity,
                    reserveCount,
                    initialPool,
                    availableAtEarliest,
                    availableAtDeadline,
                    0L,
                    appliedBatches.AsReadOnly());
            }

            internal static Result NoSolution(
                string modelId,
                string detail,
                long stockQuantity,
                long reserveCount,
                long initialPool,
                long availableAtDeadline,
                long shortageAtDeadline,
                List<AppliedBatch> appliedBatches)
            {
                return new Result(
                    Outcome.NoSolution,
                    ValidationError.None,
                    detail,
                    modelId,
                    null,
                    stockQuantity,
                    reserveCount,
                    initialPool,
                    0L,
                    availableAtDeadline,
                    shortageAtDeadline,
                    appliedBatches.AsReadOnly());
            }

            internal static Result Invalid(ValidationError error, string detail)
            {
                return new Result(
                    Outcome.InvalidData,
                    error,
                    detail,
                    null,
                    null,
                    0L,
                    0L,
                    0L,
                    0L,
                    0L,
                    0L,
                    Array.Empty<AppliedBatch>());
            }
        }

        /// <summary>
        /// Computes the earliest gather minute for <paramref name="request"/>.
        /// Input collections are never mutated. Relevant batches of the requested
        /// model are applied in ReadyMinute order; remaining ties use ordinal Id.
        /// A batch with CleanEndMinute equal to the deadline still counts.
        /// </summary>
        public static Result Evaluate(
            IReadOnlyList<ChairModel> models,
            IReadOnlyList<StockLine> stock,
            IReadOnlyList<CleanedBatch> batches,
            Request request)
        {
            if (models == null || stock == null || batches == null)
                return Result.Invalid(ValidationError.NullInput, "Models, stock and batches lists cannot be null.");

            if (!IsValidId(request.ModelId) ||
                request.RequiredCount <= 0L ||
                request.FromMinute < 0L ||
                request.DeadlineMinute < request.FromMinute)
            {
                return Result.Invalid(
                    ValidationError.InvalidRequest,
                    "Request requires a trimmed model ID, RequiredCount > 0, FromMinute >= 0 and DeadlineMinute >= FromMinute.");
            }

            var reserveByModel = new Dictionary<string, long>(models.Count, StringComparer.Ordinal);
            for (int i = 0; i < models.Count; i++)
            {
                ChairModel model = models[i];
                if (!IsValidId(model.Id) || model.ReserveCount < 0L)
                {
                    return Result.Invalid(
                        ValidationError.InvalidModel,
                        "Chair model requires a trimmed ID and ReserveCount >= 0.");
                }

                if (reserveByModel.ContainsKey(model.Id))
                {
                    return Result.Invalid(
                        ValidationError.DuplicateModelId,
                        "Duplicate chair model ID: " + model.Id);
                }

                reserveByModel.Add(model.Id, model.ReserveCount);
            }

            if (!reserveByModel.ContainsKey(request.ModelId))
            {
                return Result.Invalid(
                    ValidationError.InvalidRequest,
                    "Request references unknown chair model: " + request.ModelId);
            }

            var stockByModel = new Dictionary<string, long>(stock.Count, StringComparer.Ordinal);
            for (int i = 0; i < stock.Count; i++)
            {
                StockLine line = stock[i];
                if (!IsValidId(line.ModelId) || line.Quantity < 0L)
                {
                    return Result.Invalid(
                        ValidationError.InvalidStock,
                        "Stock line requires a trimmed model ID and Quantity >= 0.");
                }

                if (!reserveByModel.ContainsKey(line.ModelId))
                {
                    return Result.Invalid(
                        ValidationError.UnknownStockModel,
                        "Stock references unknown chair model: " + line.ModelId);
                }

                if (stockByModel.ContainsKey(line.ModelId))
                {
                    return Result.Invalid(
                        ValidationError.DuplicateStockModel,
                        "Duplicate stock definition for model: " + line.ModelId);
                }

                stockByModel.Add(line.ModelId, line.Quantity);
            }

            var batchIds = new HashSet<string>(StringComparer.Ordinal);
            var relevant = new List<CleanedBatch>();
            for (int i = 0; i < batches.Count; i++)
            {
                CleanedBatch batch = batches[i];
                if (!IsValidId(batch.Id) ||
                    !IsValidId(batch.ModelId) ||
                    batch.Quantity <= 0L ||
                    !batch.Cleaning.IsValid)
                {
                    return Result.Invalid(
                        ValidationError.InvalidBatch,
                        "Cleaned batch requires trimmed IDs, Quantity > 0 and a half-open cleaning window [start, end) with start >= 0.");
                }

                if (!batchIds.Add(batch.Id))
                {
                    return Result.Invalid(
                        ValidationError.DuplicateBatchId,
                        "Duplicate cleaned batch ID: " + batch.Id);
                }

                if (!reserveByModel.ContainsKey(batch.ModelId))
                {
                    return Result.Invalid(
                        ValidationError.UnknownBatchModel,
                        "Cleaned batch references unknown chair model: " + batch.ModelId);
                }

                if (string.Equals(batch.ModelId, request.ModelId, StringComparison.Ordinal))
                    relevant.Add(batch);
            }

            relevant.Sort(CompareBatches);

            long stockQuantity = 0L;
            stockByModel.TryGetValue(request.ModelId, out stockQuantity);
            long reserveCount = reserveByModel[request.ModelId];
            long pool = stockQuantity - reserveCount;
            long initialPool = pool;

            var applied = new List<AppliedBatch>();
            int index = 0;

            while (index < relevant.Count && relevant[index].ReadyMinute <= request.FromMinute)
            {
                if (!TryApplyMinuteGroup(relevant, ref index, request.FromMinute, true, ref pool, applied))
                {
                    return Result.Invalid(
                        ValidationError.ArithmeticOverflow,
                        "Chair pool overflow while applying batches ready by FromMinute.");
                }
            }

            if (pool >= request.RequiredCount)
            {
                long availableNow = Usable(pool);
                long deadlinePool;
                if (!TryPoolAtDeadline(relevant, pool, request.FromMinute, request.DeadlineMinute, out deadlinePool))
                {
                    return Result.Invalid(
                        ValidationError.ArithmeticOverflow,
                        "Chair pool overflow while projecting availability at the deadline.");
                }

                return Result.Ready(
                    request.ModelId,
                    request.FromMinute,
                    stockQuantity,
                    reserveCount,
                    initialPool,
                    availableNow,
                    Usable(deadlinePool),
                    applied);
            }

            while (index < relevant.Count && relevant[index].ReadyMinute <= request.DeadlineMinute)
            {
                long readyMinute = relevant[index].ReadyMinute;
                if (!TryApplyMinuteGroup(relevant, ref index, readyMinute, false, ref pool, applied))
                {
                    return Result.Invalid(
                        ValidationError.ArithmeticOverflow,
                        "Chair pool overflow while applying batches ready at minute " + readyMinute + ".");
                }

                if (pool >= request.RequiredCount)
                {
                    long deadlinePool;
                    if (!TryPoolAtDeadline(relevant, pool, readyMinute, request.DeadlineMinute, out deadlinePool))
                    {
                        return Result.Invalid(
                            ValidationError.ArithmeticOverflow,
                            "Chair pool overflow while projecting availability at the deadline.");
                    }

                    return Result.Ready(
                        request.ModelId,
                        readyMinute,
                        stockQuantity,
                        reserveCount,
                        initialPool,
                        Usable(pool),
                        Usable(deadlinePool),
                        applied);
                }
            }

            long availableAtDeadline = Usable(pool);
            long shortage = request.RequiredCount - availableAtDeadline;
            if (shortage < 0L)
                shortage = 0L;

            return Result.NoSolution(
                request.ModelId,
                "Requested chair count cannot be gathered by the deadline after reserve and cleaning.",
                stockQuantity,
                reserveCount,
                initialPool,
                availableAtDeadline,
                shortage,
                applied);
        }

        private static bool TryApplyMinuteGroup(
            List<CleanedBatch> relevant,
            ref int index,
            long minuteOrCap,
            bool alreadyReadyByFrom,
            ref long pool,
            List<AppliedBatch> applied)
        {
            long groupMinute = alreadyReadyByFrom ? relevant[index].ReadyMinute : minuteOrCap;
            while (index < relevant.Count)
            {
                CleanedBatch batch = relevant[index];
                if (alreadyReadyByFrom)
                {
                    if (batch.ReadyMinute > minuteOrCap)
                        break;
                }
                else if (batch.ReadyMinute != groupMinute)
                {
                    break;
                }

                if (!TryAdd(pool, batch.Quantity, out pool))
                    return false;

                applied.Add(new AppliedBatch(batch.Id, batch.ReadyMinute, batch.Quantity, pool));
                index++;

                if (alreadyReadyByFrom && index < relevant.Count && relevant[index].ReadyMinute > minuteOrCap)
                    break;
            }

            return true;
        }

        private static bool TryPoolAtDeadline(
            List<CleanedBatch> relevant,
            long poolAfterEarliest,
            long earliestMinute,
            long deadlineMinute,
            out long deadlinePool)
        {
            deadlinePool = poolAfterEarliest;
            for (int i = 0; i < relevant.Count; i++)
            {
                CleanedBatch batch = relevant[i];
                if (batch.ReadyMinute <= earliestMinute)
                    continue;
                if (batch.ReadyMinute > deadlineMinute)
                    break;
                if (!TryAdd(deadlinePool, batch.Quantity, out deadlinePool))
                    return false;
            }

            return true;
        }

        private static int CompareBatches(CleanedBatch a, CleanedBatch b)
        {
            int cmp = a.ReadyMinute.CompareTo(b.ReadyMinute);
            return cmp != 0 ? cmp : string.CompareOrdinal(a.Id, b.Id);
        }

        private static long Usable(long pool)
        {
            return pool > 0L ? pool : 0L;
        }

        private static bool TryAdd(long a, long b, out long sum)
        {
            if (b > 0L && a > long.MaxValue - b)
            {
                sum = 0L;
                return false;
            }

            if (b < 0L && a < long.MinValue - b)
            {
                sum = 0L;
                return false;
            }

            sum = a + b;
            return true;
        }

        private static bool IsValidId(string value)
        {
            return !string.IsNullOrWhiteSpace(value) &&
                   string.Equals(value, value.Trim(), StringComparison.Ordinal);
        }
    }
}
