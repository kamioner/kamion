using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    /// <summary>
    /// Rozlicza wydane sztuki wyposażenia eventowego według umowy i modelu
    /// na podstawie zapisów zwrotów sprawnych i uszkodzonych (B-9111).
    /// Czysty C#, bez zależności od Unity ani pozostałych kart.
    /// Jednostki: sztuki oraz ciągła oś całkowitych minut symulacji (>= 0).
    /// </summary>
    public static class EventHireReturn
    {
        public enum Status
        {
            Ok = 0,
            InvalidData = 1,
            NoSolution = 2
        }

        public enum ErrorCode
        {
            None = 0,
            NullInput = 1,
            EmptyId = 2,
            InvalidContract = 3,
            DuplicateContract = 4,
            DuplicateIssuedLine = 5,
            DuplicateReturnId = 6,
            InvalidIssuedQuantity = 7,
            InvalidReturnMinute = 8,
            InvalidReturnQuantity = 9,
            UnknownContract = 10,
            UnknownModelForContract = 11,
            SurplusReturned = 12,
            Overflow = 13,
            NoIssuedItems = 14
        }

        public readonly struct IssuedLine
        {
            public readonly string ModelId;
            public readonly long Quantity;

            public IssuedLine(string modelId, long quantity)
            {
                ModelId = modelId;
                Quantity = quantity;
            }
        }

        public readonly struct Contract
        {
            public readonly string Id;
            public readonly IReadOnlyList<IssuedLine> Lines;

            public Contract(string id, IReadOnlyList<IssuedLine> lines)
            {
                Id = id;
                Lines = lines;
            }
        }

        public readonly struct ReturnEntry
        {
            public readonly string Id;
            public readonly string ContractId;
            public readonly string ModelId;
            public readonly long Minute;
            public readonly long WorkingReturned;
            public readonly long DamagedReturned;

            public ReturnEntry(
                string id,
                string contractId,
                string modelId,
                long minute,
                long workingReturned,
                long damagedReturned)
            {
                Id = id;
                ContractId = contractId;
                ModelId = modelId;
                Minute = minute;
                WorkingReturned = workingReturned;
                DamagedReturned = damagedReturned;
            }
        }

        public sealed class ErrorInfo
        {
            public ErrorCode Code { get; }
            public string ContractId { get; }
            public string ModelId { get; }
            public string ReturnId { get; }
            public long? Minute { get; }
            public string Message { get; }

            internal ErrorInfo(
                ErrorCode code,
                string message,
                string contractId = null,
                string modelId = null,
                string returnId = null,
                long? minute = null)
            {
                Code = code;
                Message = message;
                ContractId = contractId;
                ModelId = modelId;
                ReturnId = returnId;
                Minute = minute;
            }
        }

        public sealed class LineBalance
        {
            public string ContractId { get; }
            public string ModelId { get; }
            public long Issued { get; }
            public long WorkingReturned { get; }
            public long DamagedReturned { get; }
            public long ReturnedTotal { get; }
            public long Missing { get; }

            internal LineBalance(
                string contractId,
                string modelId,
                long issued,
                long workingReturned,
                long damagedReturned)
            {
                ContractId = contractId;
                ModelId = modelId;
                Issued = issued;
                WorkingReturned = workingReturned;
                DamagedReturned = damagedReturned;
                ReturnedTotal = workingReturned + damagedReturned;
                Missing = issued - ReturnedTotal;
            }
        }

        public sealed class ContractSummary
        {
            public string ContractId { get; }
            public long Issued { get; }
            public long WorkingReturned { get; }
            public long DamagedReturned { get; }
            public long Missing { get; }

            internal ContractSummary(
                string contractId,
                long issued,
                long workingReturned,
                long damagedReturned,
                long missing)
            {
                ContractId = contractId;
                Issued = issued;
                WorkingReturned = workingReturned;
                DamagedReturned = damagedReturned;
                Missing = missing;
            }
        }

        public sealed class ModelSummary
        {
            public string ModelId { get; }
            public long Issued { get; }
            public long WorkingReturned { get; }
            public long DamagedReturned { get; }
            public long Missing { get; }

            internal ModelSummary(
                string modelId,
                long issued,
                long workingReturned,
                long damagedReturned,
                long missing)
            {
                ModelId = modelId;
                Issued = issued;
                WorkingReturned = workingReturned;
                DamagedReturned = damagedReturned;
                Missing = missing;
            }
        }

        public sealed class SettledEvent
        {
            public string ReturnId { get; }
            public string ContractId { get; }
            public string ModelId { get; }
            public long Minute { get; }
            public long WorkingReturned { get; }
            public long DamagedReturned { get; }
            public long LineRemainingAfter { get; }

            internal SettledEvent(
                string returnId,
                string contractId,
                string modelId,
                long minute,
                long workingReturned,
                long damagedReturned,
                long lineRemainingAfter)
            {
                ReturnId = returnId;
                ContractId = contractId;
                ModelId = modelId;
                Minute = minute;
                WorkingReturned = workingReturned;
                DamagedReturned = damagedReturned;
                LineRemainingAfter = lineRemainingAfter;
            }
        }

        public sealed class Result
        {
            private static readonly IReadOnlyList<LineBalance> EmptyLines = Array.Empty<LineBalance>();
            private static readonly IReadOnlyList<ContractSummary> EmptyContracts = Array.Empty<ContractSummary>();
            private static readonly IReadOnlyList<ModelSummary> EmptyModels = Array.Empty<ModelSummary>();
            private static readonly IReadOnlyList<SettledEvent> EmptyEvents = Array.Empty<SettledEvent>();

            public Status Status { get; }
            public ErrorInfo Error { get; }
            public IReadOnlyList<LineBalance> Lines { get; }
            public IReadOnlyList<LineBalance> ShortageLines { get; }
            public IReadOnlyList<LineBalance> DamagedLines { get; }
            public IReadOnlyList<ContractSummary> Contracts { get; }
            public IReadOnlyList<ModelSummary> Models { get; }
            public IReadOnlyList<SettledEvent> Events { get; }
            public long TotalIssued { get; }
            public long TotalWorkingReturned { get; }
            public long TotalDamagedReturned { get; }
            public long TotalMissing { get; }
            public bool IsSuccess => Status == Status.Ok;

            private Result(
                Status status,
                ErrorInfo error,
                IReadOnlyList<LineBalance> lines,
                IReadOnlyList<LineBalance> shortageLines,
                IReadOnlyList<LineBalance> damagedLines,
                IReadOnlyList<ContractSummary> contracts,
                IReadOnlyList<ModelSummary> models,
                IReadOnlyList<SettledEvent> events,
                long totalIssued,
                long totalWorkingReturned,
                long totalDamagedReturned,
                long totalMissing)
            {
                Status = status;
                Error = error;
                Lines = lines;
                ShortageLines = shortageLines;
                DamagedLines = damagedLines;
                Contracts = contracts;
                Models = models;
                Events = events;
                TotalIssued = totalIssued;
                TotalWorkingReturned = totalWorkingReturned;
                TotalDamagedReturned = totalDamagedReturned;
                TotalMissing = totalMissing;
            }

            internal static Result Success(
                List<LineBalance> lines,
                List<LineBalance> shortageLines,
                List<LineBalance> damagedLines,
                List<ContractSummary> contracts,
                List<ModelSummary> models,
                List<SettledEvent> events,
                long totalIssued,
                long totalWorkingReturned,
                long totalDamagedReturned,
                long totalMissing)
            {
                return new Result(
                    Status.Ok,
                    null,
                    lines.AsReadOnly(),
                    shortageLines.AsReadOnly(),
                    damagedLines.AsReadOnly(),
                    contracts.AsReadOnly(),
                    models.AsReadOnly(),
                    events.AsReadOnly(),
                    totalIssued,
                    totalWorkingReturned,
                    totalDamagedReturned,
                    totalMissing);
            }

            internal static Result Invalid(
                ErrorCode code,
                string message,
                string contractId = null,
                string modelId = null,
                string returnId = null,
                long? minute = null)
            {
                return new Result(
                    Status.InvalidData,
                    new ErrorInfo(code, message, contractId, modelId, returnId, minute),
                    EmptyLines,
                    EmptyLines,
                    EmptyLines,
                    EmptyContracts,
                    EmptyModels,
                    EmptyEvents,
                    0L,
                    0L,
                    0L,
                    0L);
            }

            internal static Result NoSolution(ErrorCode code, string message)
            {
                return new Result(
                    Status.NoSolution,
                    new ErrorInfo(code, message),
                    EmptyLines,
                    EmptyLines,
                    EmptyLines,
                    EmptyContracts,
                    EmptyModels,
                    EmptyEvents,
                    0L,
                    0L,
                    0L,
                    0L);
            }
        }

        private sealed class LineState
        {
            public readonly string ContractId;
            public readonly string ModelId;
            public readonly long Issued;
            public long WorkingReturned;
            public long DamagedReturned;

            public long ReturnedTotal => WorkingReturned + DamagedReturned;
            public long Remaining => Issued - ReturnedTotal;

            public LineState(string contractId, string modelId, long issued)
            {
                ContractId = contractId;
                ModelId = modelId;
                Issued = issued;
            }
        }

        private struct Accumulator
        {
            public long Issued;
            public long Working;
            public long Damaged;
            public long Missing;

            public bool TryAddLine(LineBalance line)
            {
                if (!TryAdd(Issued, line.Issued, out long nextIssued)) return false;
                if (!TryAdd(Working, line.WorkingReturned, out long nextWorking)) return false;
                if (!TryAdd(Damaged, line.DamagedReturned, out long nextDamaged)) return false;
                if (!TryAdd(Missing, line.Missing, out long nextMissing)) return false;

                Issued = nextIssued;
                Working = nextWorking;
                Damaged = nextDamaged;
                Missing = nextMissing;
                return true;
            }
        }

        /// <summary>
        /// Rozlicza wydane pozycje umów z zapisami zwrotów.
        /// Nadwyżka w dowolnej parze (umowa, model) jest błędem niezależnie od niedoboru w innej umowie.
        /// Kolejność przetwarzania zdarzeń: minuta rosnąco, remisy według ID zwrotu (Ordinal).
        /// Listy wejściowe nie są modyfikowane.
        /// </summary>
        public static Result Reconcile(
            IReadOnlyList<Contract> contracts,
            IReadOnlyList<ReturnEntry> returns)
        {
            if (contracts == null)
                return Result.Invalid(ErrorCode.NullInput, "Lista umów nie może być null.");
            if (returns == null)
                return Result.Invalid(ErrorCode.NullInput, "Lista zwrotów nie może być null.");

            if (contracts.Count == 0 && returns.Count == 0)
                return Result.NoSolution(ErrorCode.NoIssuedItems, "Brak wydanych pozycji umów do rozliczenia.");

            // 1. Walidacja definicji umów i pozycji wydania (unikalność Ordinal, ilości > 0).
            var contractLines = new Dictionary<string, Dictionary<string, LineState>>(contracts.Count, StringComparer.Ordinal);
            var allLineStates = new List<LineState>();

            for (int i = 0; i < contracts.Count; i++)
            {
                var contract = contracts[i];
                if (string.IsNullOrWhiteSpace(contract.Id))
                    return Result.Invalid(ErrorCode.EmptyId, "ID umowy nie może być puste.");
                if (contractLines.ContainsKey(contract.Id))
                    return Result.Invalid(
                        ErrorCode.DuplicateContract,
                        "Duplikat definicji umowy.",
                        contractId: contract.Id);
                if (contract.Lines == null || contract.Lines.Count == 0)
                    return Result.Invalid(
                        ErrorCode.InvalidContract,
                        "Umowa musi zawierać co najmniej jedną wydaną pozycję.",
                        contractId: contract.Id);

                var models = new Dictionary<string, LineState>(contract.Lines.Count, StringComparer.Ordinal);
                for (int j = 0; j < contract.Lines.Count; j++)
                {
                    var line = contract.Lines[j];
                    if (string.IsNullOrWhiteSpace(line.ModelId))
                        return Result.Invalid(
                            ErrorCode.EmptyId,
                            "ID modelu w umowie nie może być puste.",
                            contractId: contract.Id);
                    if (models.ContainsKey(line.ModelId))
                        return Result.Invalid(
                            ErrorCode.DuplicateIssuedLine,
                            "Duplikat modelu w ramach tej samej umowy.",
                            contractId: contract.Id,
                            modelId: line.ModelId);
                    if (line.Quantity <= 0L)
                        return Result.Invalid(
                            ErrorCode.InvalidIssuedQuantity,
                            "Wydana liczba sztuk musi być dodatnia.",
                            contractId: contract.Id,
                            modelId: line.ModelId);

                    var state = new LineState(contract.Id, line.ModelId, line.Quantity);
                    models.Add(line.ModelId, state);
                    allLineStates.Add(state);
                }

                contractLines.Add(contract.Id, models);
            }

            // 2. Walidacja nagłówków zwrotów (unikalne ID, zakresy, odwołania, przepełnienie pojedynczego wpisu).
            var seenReturnIds = new HashSet<string>(StringComparer.Ordinal);
            var order = new int[returns.Count];

            for (int i = 0; i < returns.Count; i++)
            {
                var entry = returns[i];
                if (string.IsNullOrWhiteSpace(entry.Id))
                    return Result.Invalid(ErrorCode.EmptyId, "ID zwrotu nie może być puste.");
                if (!seenReturnIds.Add(entry.Id))
                    return Result.Invalid(
                        ErrorCode.DuplicateReturnId,
                        "Duplikat ID zapisu zwrotu.",
                        contractId: entry.ContractId,
                        modelId: entry.ModelId,
                        returnId: entry.Id,
                        minute: entry.Minute);
                if (string.IsNullOrWhiteSpace(entry.ContractId))
                    return Result.Invalid(
                        ErrorCode.EmptyId,
                        "ID umowy w zwrocie nie może być puste.",
                        modelId: entry.ModelId,
                        returnId: entry.Id,
                        minute: entry.Minute);
                if (string.IsNullOrWhiteSpace(entry.ModelId))
                    return Result.Invalid(
                        ErrorCode.EmptyId,
                        "ID modelu w zwrocie nie może być puste.",
                        contractId: entry.ContractId,
                        returnId: entry.Id,
                        minute: entry.Minute);
                if (entry.Minute < 0L)
                    return Result.Invalid(
                        ErrorCode.InvalidReturnMinute,
                        "Minuta symulacji zwrotu nie może być ujemna.",
                        contractId: entry.ContractId,
                        modelId: entry.ModelId,
                        returnId: entry.Id,
                        minute: entry.Minute);
                if (entry.WorkingReturned < 0L || entry.DamagedReturned < 0L)
                    return Result.Invalid(
                        ErrorCode.InvalidReturnQuantity,
                        "Liczba zwróconych sztuk sprawnych i uszkodzonych nie może być ujemna.",
                        contractId: entry.ContractId,
                        modelId: entry.ModelId,
                        returnId: entry.Id,
                        minute: entry.Minute);
                if (entry.WorkingReturned == 0L && entry.DamagedReturned == 0L)
                    return Result.Invalid(
                        ErrorCode.InvalidReturnQuantity,
                        "Zapis zwrotu musi zawierać co najmniej jedną sztukę sprawną lub uszkodzoną.",
                        contractId: entry.ContractId,
                        modelId: entry.ModelId,
                        returnId: entry.Id,
                        minute: entry.Minute);
                if (!TryAdd(entry.WorkingReturned, entry.DamagedReturned, out _))
                    return Result.Invalid(
                        ErrorCode.Overflow,
                        "Przepełnienie sumy sztuk sprawnych i uszkodzonych w pojedynczym zapisie zwrotu.",
                        contractId: entry.ContractId,
                        modelId: entry.ModelId,
                        returnId: entry.Id,
                        minute: entry.Minute);
                if (!contractLines.TryGetValue(entry.ContractId, out var models))
                    return Result.Invalid(
                        ErrorCode.UnknownContract,
                        "Zwrot odwołuje się do nieznanej umowy.",
                        contractId: entry.ContractId,
                        modelId: entry.ModelId,
                        returnId: entry.Id,
                        minute: entry.Minute);
                if (!models.ContainsKey(entry.ModelId))
                    return Result.Invalid(
                        ErrorCode.UnknownModelForContract,
                        "Zwrot odwołuje się do modelu nieznanego w tej umowie.",
                        contractId: entry.ContractId,
                        modelId: entry.ModelId,
                        returnId: entry.Id,
                        minute: entry.Minute);

                order[i] = i;
            }

            // 3. Sortowanie indeksów zdarzeń bez mutowania wejścia: minuta rosnąco, remisy po ID Ordinal.
            Array.Sort(order, (a, b) =>
            {
                int cmp = returns[a].Minute.CompareTo(returns[b].Minute);
                return cmp != 0 ? cmp : string.CompareOrdinal(returns[a].Id, returns[b].Id);
            });

            // 4. Naliczanie zwrotów per (umowa, model); nadwyżka w jednej umowie jest zawsze błędem.
            var settledEvents = new List<SettledEvent>(order.Length);
            for (int i = 0; i < order.Length; i++)
            {
                var entry = returns[order[i]];
                var state = contractLines[entry.ContractId][entry.ModelId];
                long entryTotal = entry.WorkingReturned + entry.DamagedReturned;
                long remainingBefore = state.Remaining;

                if (entryTotal > remainingBefore)
                {
                    return Result.Invalid(
                        ErrorCode.SurplusReturned,
                        "Zwrot przekracza liczbę sztuk wydanych dla tej umowy i modelu.",
                        contractId: entry.ContractId,
                        modelId: entry.ModelId,
                        returnId: entry.Id,
                        minute: entry.Minute);
                }

                state.WorkingReturned += entry.WorkingReturned;
                state.DamagedReturned += entry.DamagedReturned;
                long remainingAfter = remainingBefore - entryTotal;

                settledEvents.Add(new SettledEvent(
                    entry.Id,
                    entry.ContractId,
                    entry.ModelId,
                    entry.Minute,
                    entry.WorkingReturned,
                    entry.DamagedReturned,
                    remainingAfter));
            }

            // 5. Budowa wyników posortowanych deterministycznie (Ordinal).
            allLineStates.Sort((a, b) =>
            {
                int cmp = string.CompareOrdinal(a.ContractId, b.ContractId);
                return cmp != 0 ? cmp : string.CompareOrdinal(a.ModelId, b.ModelId);
            });

            var lines = new List<LineBalance>(allLineStates.Count);
            var shortageLines = new List<LineBalance>();
            var damagedLines = new List<LineBalance>();
            var contractAgg = new Dictionary<string, Accumulator>(contracts.Count, StringComparer.Ordinal);
            var modelAgg = new Dictionary<string, Accumulator>(StringComparer.Ordinal);
            var totalAgg = new Accumulator();

            for (int i = 0; i < allLineStates.Count; i++)
            {
                var state = allLineStates[i];
                var balance = new LineBalance(
                    state.ContractId,
                    state.ModelId,
                    state.Issued,
                    state.WorkingReturned,
                    state.DamagedReturned);

                lines.Add(balance);
                if (balance.Missing > 0L)
                    shortageLines.Add(balance);
                if (balance.DamagedReturned > 0L)
                    damagedLines.Add(balance);

                contractAgg.TryGetValue(balance.ContractId, out var cAcc);
                if (!cAcc.TryAddLine(balance))
                    return Result.Invalid(
                        ErrorCode.Overflow,
                        "Przepełnienie podsumowania dla umowy.",
                        contractId: balance.ContractId);
                contractAgg[balance.ContractId] = cAcc;

                modelAgg.TryGetValue(balance.ModelId, out var mAcc);
                if (!mAcc.TryAddLine(balance))
                    return Result.Invalid(
                        ErrorCode.Overflow,
                        "Przepełnienie podsumowania dla modelu.",
                        modelId: balance.ModelId);
                modelAgg[balance.ModelId] = mAcc;

                if (!totalAgg.TryAddLine(balance))
                    return Result.Invalid(
                        ErrorCode.Overflow,
                        "Przepełnienie łącznego podsumowania zwrotów.");
            }

            var contractSummaries = new List<ContractSummary>(contractAgg.Count);
            foreach (var pair in contractAgg)
            {
                contractSummaries.Add(new ContractSummary(
                    pair.Key,
                    pair.Value.Issued,
                    pair.Value.Working,
                    pair.Value.Damaged,
                    pair.Value.Missing));
            }
            contractSummaries.Sort((a, b) => string.CompareOrdinal(a.ContractId, b.ContractId));

            var modelSummaries = new List<ModelSummary>(modelAgg.Count);
            foreach (var pair in modelAgg)
            {
                modelSummaries.Add(new ModelSummary(
                    pair.Key,
                    pair.Value.Issued,
                    pair.Value.Working,
                    pair.Value.Damaged,
                    pair.Value.Missing));
            }
            modelSummaries.Sort((a, b) => string.CompareOrdinal(a.ModelId, b.ModelId));

            return Result.Success(
                lines,
                shortageLines,
                damagedLines,
                contractSummaries,
                modelSummaries,
                settledEvents,
                totalAgg.Issued,
                totalAgg.Working,
                totalAgg.Damaged,
                totalAgg.Missing);
        }

        private static bool TryAdd(long a, long b, out long sum)
        {
            if (a > long.MaxValue - b)
            {
                sum = 0L;
                return false;
            }
            sum = a + b;
            return true;
        }
    }
}
