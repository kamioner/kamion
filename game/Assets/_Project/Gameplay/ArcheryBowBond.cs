using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    // B-10214 · Kaucje za łuki klubowe: dla łuków wydanych i zwróconych do chwili rozliczenia
    // (zdarzenia o minucie <= SettleMinute, w tym zwrot dokładnie w chwili rozliczenia)
    // liczy zwolnioną i zatrzymaną kaucję według kwot z manifestu (grosze). Zwrot dokładnie
    // w chwili rozliczenia jest uwzględniany, ponowny zwrot tego samego łuku w oknie rozliczenia
    // jest odrzucany jako błędne dane. Potrącenie za naprawę jest ograniczone do kaucji łuku
    // (min(koszt, kaucja)), a nadwyżka ponad kaucję jest wykazywana jako UncoveredRepairGrosze.
    // Zachowanie sumy: zwolniona + zatrzymana + potrącenia == suma kaucji wydanych łuków.
    // Wejście nie jest modyfikowane. Parametry fikcyjnego scenariusza: WORKING_VALUE.
    public static class ArcheryBowBond
    {
        public enum Outcome
        {
            FitBlocked,
            InvalidData,
            Settled
        }

        public enum EventKind
        {
            Issue,
            Return
        }

        // Kaucja (w groszach) za jeden łuk danego modelu, według manifestu.
        public readonly struct ManifestEntry
        {
            public readonly string ModelId;
            public readonly long DepositGrosze;

            public ManifestEntry(string modelId, long depositGrosze)
            {
                ModelId = modelId;
                DepositGrosze = depositGrosze;
            }
        }

        // Pojedyncze zdarzenie dotyczące łuku. Czas w ciągłych całkowitych minutach symulacji.
        // Dla Issue istotne są ModelId i Minute; dla Return — Minute i RepairGrosze (grosze).
        public readonly struct BowEvent
        {
            public readonly EventKind Kind;
            public readonly string Id;
            public readonly string BowId;
            public readonly string ModelId;
            public readonly long Minute;
            public readonly long RepairGrosze;

            public BowEvent(
                EventKind kind,
                string id,
                string bowId,
                string modelId,
                long minute,
                long repairGrosze)
            {
                Kind = kind;
                Id = id;
                BowId = bowId;
                ModelId = modelId;
                Minute = minute;
                RepairGrosze = repairGrosze;
            }
        }

        public readonly struct BowSettlement
        {
            public readonly string BowId;
            public readonly string ModelId;
            public readonly long DepositGrosze;
            public readonly bool Returned;
            public readonly long? ReturnMinute;
            public readonly string ReturnEventId;
            public readonly long RepairGrosze;
            public readonly long UncoveredRepairGrosze;
            public readonly long WithheldGrosze;
            public readonly long ReleasedGrosze;
            public readonly long RetainedGrosze;

            internal BowSettlement(
                string bowId,
                string modelId,
                long depositGrosze,
                bool returned,
                long? returnMinute,
                string returnEventId,
                long repairGrosze,
                long uncoveredRepairGrosze,
                long withheldGrosze,
                long releasedGrosze,
                long retainedGrosze)
            {
                BowId = bowId;
                ModelId = modelId;
                DepositGrosze = depositGrosze;
                Returned = returned;
                ReturnMinute = returnMinute;
                ReturnEventId = returnEventId;
                RepairGrosze = repairGrosze;
                UncoveredRepairGrosze = uncoveredRepairGrosze;
                WithheldGrosze = withheldGrosze;
                ReleasedGrosze = releasedGrosze;
                RetainedGrosze = retainedGrosze;
            }
        }

        public sealed class Report
        {
            public long SettleMinute { get; }
            public IReadOnlyList<BowSettlement> Bows { get; }
            public long TotalIssued { get; }
            public long TotalReturned { get; }
            public long TotalDepositGrosze { get; }
            public long TotalReleasedGrosze { get; }
            public long TotalRetainedGrosze { get; }
            public long TotalWithheldGrosze { get; }
            public long TotalUncoveredRepairGrosze { get; }
            public bool SumConserved { get; }
            public long EventsApplied { get; }
            public long EventsIgnored { get; }

            internal Report(
                long settleMinute,
                List<BowSettlement> bows,
                long totalIssued,
                long totalReturned,
                long totalDepositGrosze,
                long totalReleasedGrosze,
                long totalRetainedGrosze,
                long totalWithheldGrosze,
                long totalUncoveredRepairGrosze,
                bool sumConserved,
                long eventsApplied,
                long eventsIgnored)
            {
                SettleMinute = settleMinute;
                Bows = bows.AsReadOnly();
                TotalIssued = totalIssued;
                TotalReturned = totalReturned;
                TotalDepositGrosze = totalDepositGrosze;
                TotalReleasedGrosze = totalReleasedGrosze;
                TotalRetainedGrosze = totalRetainedGrosze;
                TotalWithheldGrosze = totalWithheldGrosze;
                TotalUncoveredRepairGrosze = totalUncoveredRepairGrosze;
                SumConserved = sumConserved;
                EventsApplied = eventsApplied;
                EventsIgnored = eventsIgnored;
            }
        }

        public sealed class Result
        {
            public CargoFit.Verdict FitStatus { get; }
            public IReadOnlyList<CargoFit.Feature> MissingFeatures { get; }
            public Outcome Status { get; }
            public string Error { get; }
            public Report Output { get; }

            internal Result(
                CargoFit.Verdict fitStatus,
                IReadOnlyList<CargoFit.Feature> missingFeatures,
                Outcome status,
                string error,
                Report output)
            {
                FitStatus = fitStatus;
                MissingFeatures = missingFeatures ?? Array.Empty<CargoFit.Feature>();
                Status = status;
                Error = error;
                Output = output;
            }
        }

        private sealed class BowState
        {
            public string ModelId;
            public long DepositGrosze;
            public long IssueMinute;
            public bool IssuedApplied;
            public bool Returned;
            public long? ReturnMinute;
            public string ReturnEventId;
            public long RepairGrosze;
        }

        // Przed rozliczeniem dla sprzętu na paletach wywołuje CargoFit.Check(Pallets, declared).
        // Unknown i Incompatible zwracają FitBlocked bez wyniku (przed walidacją danych).
        // InvalidData (Output = null): kolekcja null, ujemna minuta rozliczenia, błędne lub
        // zduplikowane ordinal ID (modeli, zdarzeń, wydanych łuków), kaucja <= 0, ujemna minuta
        // lub koszt naprawy, niezdefiniowany rodzaj zdarzenia, wydanie nieznanego modelu, zwrot
        // nieznanego łuku, zwrot przed wydaniem, ponowny zwrot łuku w oknie rozliczenia oraz
        // przepełnienie long przy sumowaniu.
        // Settled (Output != null): rozliczenie w oknie [0, SettleMinute]; zdarzenia spoza okna
        // są walidowane strukturalnie i zliczane w EventsIgnored. Kolejność zdarzeń tej samej
        // minuty jest zachowana; wynikowa lista łuków sortowana ordinal po BowId.
        public static Result Evaluate(
            CargoFit.Feature? declared,
            long settleMinute,
            IReadOnlyList<ManifestEntry> manifest,
            IReadOnlyList<BowEvent> events)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
            {
                var missing = fit.Missing == null || fit.Missing.Count == 0
                    ? (IReadOnlyList<CargoFit.Feature>)Array.Empty<CargoFit.Feature>()
                    : new List<CargoFit.Feature>(fit.Missing).AsReadOnly();
                return new Result(fit.Status, missing, Outcome.FitBlocked, null, null);
            }

            if (settleMinute < 0L)
                return Invalid("Settle minute must be non-negative.");
            if (manifest == null)
                return Invalid("Manifest collection is null.");
            if (events == null)
                return Invalid("Events collection is null.");

            var deposits = new Dictionary<string, long>(StringComparer.Ordinal);
            for (int i = 0; i < manifest.Count; i++)
            {
                var entry = manifest[i];
                if (!IsValidId(entry.ModelId))
                    return Invalid($"Manifest entry at index {i} has an invalid model ID.");
                if (deposits.ContainsKey(entry.ModelId))
                    return Invalid($"Duplicate manifest model ID '{entry.ModelId}'.");
                if (entry.DepositGrosze <= 0L)
                    return Invalid($"Manifest model '{entry.ModelId}' must have a positive deposit.");
                deposits.Add(entry.ModelId, entry.DepositGrosze);
            }

            var eventIds = new HashSet<string>(StringComparer.Ordinal);
            var bows = new Dictionary<string, BowState>(StringComparer.Ordinal);
            var order = new int[events.Count];

            for (int i = 0; i < events.Count; i++)
            {
                var ev = events[i];
                if (!IsValidId(ev.Id))
                    return Invalid($"Event at index {i} has an invalid ID.");
                if (!eventIds.Add(ev.Id))
                    return Invalid($"Duplicate event ID '{ev.Id}'.");
                if (!IsValidId(ev.BowId))
                    return Invalid($"Event '{ev.Id}' has an invalid bow ID.");
                if (ev.Minute < 0L)
                    return Invalid($"Event '{ev.Id}' has negative minute {ev.Minute}.");
                if (ev.Kind != EventKind.Issue && ev.Kind != EventKind.Return)
                    return Invalid($"Event '{ev.Id}' has an undefined kind.");

                if (ev.Kind == EventKind.Issue)
                {
                    if (!IsValidId(ev.ModelId) || !deposits.ContainsKey(ev.ModelId))
                        return Invalid($"Issue event '{ev.Id}' references unknown model '{ev.ModelId}'.");
                    if (bows.ContainsKey(ev.BowId))
                        return Invalid($"Duplicate issue for bow '{ev.BowId}'.");

                    bows.Add(ev.BowId, new BowState
                    {
                        ModelId = ev.ModelId,
                        DepositGrosze = deposits[ev.ModelId],
                        IssueMinute = ev.Minute
                    });
                }
                else
                {
                    if (ev.RepairGrosze < 0L)
                        return Invalid($"Return event '{ev.Id}' has negative repair cost {ev.RepairGrosze}.");
                }

                order[i] = i;
            }

            // Odwołania zwrotów i ich minuta względem wydania sprawdzane po zebraniu wszystkich wydań.
            for (int i = 0; i < events.Count; i++)
            {
                var ev = events[i];
                if (ev.Kind != EventKind.Return)
                    continue;

                if (!bows.TryGetValue(ev.BowId, out var state))
                    return Invalid($"Return event '{ev.Id}' references unknown bow '{ev.BowId}'.");
                if (ev.Minute < state.IssueMinute)
                    return Invalid($"Return event '{ev.Id}' precedes the issue minute of bow '{ev.BowId}'.");
            }

            // Kolejność zdarzeń: rosnąco po minucie, remisy tej samej minuty w kolejności wejścia.
            Array.Sort(order, (a, b) =>
            {
                int time = events[a].Minute.CompareTo(events[b].Minute);
                return time != 0 ? time : a.CompareTo(b);
            });

            long eventsApplied = 0L;
            long eventsIgnored = 0L;
            for (int k = 0; k < order.Length; k++)
            {
                var ev = events[order[k]];
                if (ev.Minute > settleMinute)
                {
                    eventsIgnored++;
                    continue;
                }

                eventsApplied++;
                var state = bows[ev.BowId];
                if (ev.Kind == EventKind.Issue)
                {
                    state.IssuedApplied = true;
                }
                else
                {
                    if (!state.IssuedApplied)
                        return Invalid($"Return event '{ev.Id}' precedes the issue of bow '{ev.BowId}' within the settlement window.");
                    if (state.Returned)
                        return Invalid($"Repeated return of bow '{ev.BowId}' rejected (event '{ev.Id}').");

                    state.Returned = true;
                    state.ReturnMinute = ev.Minute;
                    state.ReturnEventId = ev.Id;
                    state.RepairGrosze = ev.RepairGrosze;
                }
            }

            var settlements = new List<BowSettlement>();
            long totalIssued = 0L;
            long totalReturned = 0L;
            long totalDeposit = 0L;
            long totalReleased = 0L;
            long totalRetained = 0L;
            long totalWithheld = 0L;
            long totalUncoveredRepair = 0L;

            foreach (var pair in bows)
            {
                var state = pair.Value;
                if (!state.IssuedApplied)
                    continue;

                // Potrącenie ograniczone do kaucji: min(koszt naprawy, kaucja) bez przepełnienia.
                long withheld = 0L;
                long released = 0L;
                long retained = state.DepositGrosze;
                long uncoveredRepair = 0L;
                if (state.Returned)
                {
                    if (state.RepairGrosze > state.DepositGrosze)
                    {
                        withheld = state.DepositGrosze;
                        uncoveredRepair = state.RepairGrosze - state.DepositGrosze;
                    }
                    else
                    {
                        withheld = state.RepairGrosze;
                    }

                    released = state.DepositGrosze - withheld;
                    retained = 0L;
                }

                if (!TryAdd(totalIssued, 1L, out totalIssued) ||
                    (state.Returned && !TryAdd(totalReturned, 1L, out totalReturned)) ||
                    !TryAdd(totalDeposit, state.DepositGrosze, out totalDeposit) ||
                    !TryAdd(totalReleased, released, out totalReleased) ||
                    !TryAdd(totalRetained, retained, out totalRetained) ||
                    !TryAdd(totalWithheld, withheld, out totalWithheld) ||
                    !TryAdd(totalUncoveredRepair, uncoveredRepair, out totalUncoveredRepair))
                {
                    return Invalid("Deposit or repair totals overflow long.");
                }

                settlements.Add(new BowSettlement(
                    pair.Key,
                    state.ModelId,
                    state.DepositGrosze,
                    state.Returned,
                    state.ReturnMinute,
                    state.ReturnEventId,
                    state.RepairGrosze,
                    uncoveredRepair,
                    withheld,
                    released,
                    retained));
            }

            settlements.Sort((a, b) => string.CompareOrdinal(a.BowId, b.BowId));

            // Zachowanie sumy: zwolniona + zatrzymana + potrącenia == suma kaucji wydanych łuków.
            bool sumConserved =
                TryAdd(totalReleased, totalRetained, out long releasedRetained) &&
                TryAdd(releasedRetained, totalWithheld, out long all) &&
                all == totalDeposit;
            if (!sumConserved)
                return Invalid("Sum conservation check failed (released + retained + withheld != total deposit).");

            return new Result(
                fit.Status,
                Array.Empty<CargoFit.Feature>(),
                Outcome.Settled,
                null,
                new Report(
                    settleMinute,
                    settlements,
                    totalIssued,
                    totalReturned,
                    totalDeposit,
                    totalReleased,
                    totalRetained,
                    totalWithheld,
                    totalUncoveredRepair,
                    sumConserved,
                    eventsApplied,
                    eventsIgnored));
        }

        private static bool IsValidId(string id)
        {
            return !string.IsNullOrWhiteSpace(id) &&
                   string.Equals(id, id.Trim(), StringComparison.Ordinal);
        }

        private static Result Invalid(string error)
        {
            return new Result(
                CargoFit.Verdict.Compatible,
                Array.Empty<CargoFit.Feature>(),
                Outcome.InvalidData,
                error,
                null);
        }

        private static bool TryAdd(long current, long addend, out long result)
        {
            if (addend > long.MaxValue - current)
            {
                result = 0L;
                return false;
            }

            result = current + addend;
            return true;
        }
    }
}
