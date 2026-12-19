using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    // B-9914 · Kaucje za kije: dla kijów wydanych i zwróconych do chwili rozliczenia
    // (zdarzenia o minucie <= SettleMinute, w tym zwrot dokładnie w chwili rozliczenia)
    // liczy zwolnioną i zatrzymaną kaucję według kwot z manifestu (grosze). Zwrot w chwili
    // rozliczenia jest uwzględniany, ponowny zwrot tego samego kija jest odrzucany jako
    // błędne dane. Potrącenie za uszkodzenie jest ograniczone do kaucji kija
    // (min(koszt, kaucja)), więc koszt przewyższający kaucję jednego kija nie opuszcza
    // bilansu poniżej zera. Zachowanie sumy: zwolniona + zatrzymana + potrącenia ==
    // suma kaucji wydanych kijów. Zdarzenia poza oknem rozliczenia są ignorowane przy
    // rozliczeniu, ale walidowane strukturalnie. Wejście nie jest modyfikowane.
    public static class FloorballStickBond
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

        // Kaucja (grosze) za jeden kij danego modelu, według manifestu.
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

        // Pojedyncze zdarzenie na kiju. Dla Issue ważne są ModelId i Minute,
        // dla Return — Minute i DamageGrosze (koszt uszkodzenia, grosze).
        public readonly struct StickEvent
        {
            public readonly EventKind Kind;
            public readonly string Id;
            public readonly string StickId;
            public readonly string ModelId;
            public readonly long Minute;
            public readonly long DamageGrosze;

            public StickEvent(EventKind kind, string id, string stickId, string modelId,
                long minute, long damageGrosze)
            {
                Kind = kind;
                Id = id;
                StickId = stickId;
                ModelId = modelId;
                Minute = minute;
                DamageGrosze = damageGrosze;
            }
        }

        public readonly struct StickSettlement
        {
            public readonly string StickId;
            public readonly string ModelId;
            public readonly long DepositGrosze;
            public readonly bool Returned;
            public readonly long? ReturnMinute;
            public readonly string ReturnEventId;
            public readonly long DamageGrosze;
            public readonly long WithheldGrosze;
            public readonly long ReleasedGrosze;
            public readonly long RetainedGrosze;

            internal StickSettlement(
                string stickId,
                string modelId,
                long depositGrosze,
                bool returned,
                long? returnMinute,
                string returnEventId,
                long damageGrosze,
                long withheldGrosze,
                long releasedGrosze,
                long retainedGrosze)
            {
                StickId = stickId;
                ModelId = modelId;
                DepositGrosze = depositGrosze;
                Returned = returned;
                ReturnMinute = returnMinute;
                ReturnEventId = returnEventId;
                DamageGrosze = damageGrosze;
                WithheldGrosze = withheldGrosze;
                ReleasedGrosze = releasedGrosze;
                RetainedGrosze = retainedGrosze;
            }
        }

        public sealed class Report
        {
            public long SettleMinute { get; }
            public IReadOnlyList<StickSettlement> Sticks { get; }
            public long TotalIssued { get; }
            public long TotalReturned { get; }
            public long TotalDepositGrosze { get; }
            public long TotalReleasedGrosze { get; }
            public long TotalRetainedGrosze { get; }
            public long TotalWithheldGrosze { get; }
            public bool SumConserved { get; }
            public long EventsApplied { get; }
            public long EventsIgnored { get; }

            internal Report(
                long settleMinute,
                List<StickSettlement> sticks,
                long totalIssued,
                long totalReturned,
                long totalDepositGrosze,
                long totalReleasedGrosze,
                long totalRetainedGrosze,
                long totalWithheldGrosze,
                bool sumConserved,
                long eventsApplied,
                long eventsIgnored)
            {
                SettleMinute = settleMinute;
                Sticks = sticks.AsReadOnly();
                TotalIssued = totalIssued;
                TotalReturned = totalReturned;
                TotalDepositGrosze = totalDepositGrosze;
                TotalReleasedGrosze = totalReleasedGrosze;
                TotalRetainedGrosze = totalRetainedGrosze;
                TotalWithheldGrosze = totalWithheldGrosze;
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

        private sealed class StickState
        {
            public string ModelId;
            public long DepositGrosze;
            public bool IssuedApplied;
            public bool Returned;
            public long? ReturnMinute;
            public string ReturnEventId;
            public long DamageGrosze;
        }

        // Przed rozliczeniem dla sprzętu na paletach wywołuje CargoFit.Check(Pallets, declared).
        // Unknown i Incompatible zwracają FitBlocked z werdyptem i Output = null (przed walidacją danych).
        // InvalidData (Output = null): kolekcja null, ujemna minuta rozliczenia, błędne lub
        // zduplikowane ordinal ID (modeli, zdarzeń, kijów), kaucja <= 0, ujemna minuta lub
        // koszt zdarzenia, niezdefiniowany rodzaj zdarzenia, wydanie nieznanego modelu,
        // odwołanie zwrotu do nieznanego kija, zwrot przed wydaniem, ponowny zwrot kija
        // oraz przepełnienie long przy sumowaniu kaucji.
        // Settled (Output != null): rozliczenie w oknie [0, SettleMinute]; zdarzenia spoza
        // okna nie są rozliczane. Kolejność zdarzeń wejścia jest zachowana (sortowanie po
        // minucie, remisy w kolejności wejścia); lista kijów w wyniku sortowana ordinal po StickId.
        public static Result Evaluate(
            CargoFit.Feature? declared,
            long settleMinute,
            IReadOnlyList<ManifestEntry> manifest,
            IReadOnlyList<StickEvent> events)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return new Result(fit.Status, fit.Missing, Outcome.FitBlocked, null, null);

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
            var sticks = new Dictionary<string, StickState>(StringComparer.Ordinal);
            var order = new int[events.Count];
            for (int i = 0; i < events.Count; i++)
            {
                var ev = events[i];
                if (!IsValidId(ev.Id))
                    return Invalid($"Event at index {i} has an invalid ID.");
                if (!eventIds.Add(ev.Id))
                    return Invalid($"Duplicate event ID '{ev.Id}'.");
                if (!IsValidId(ev.StickId))
                    return Invalid($"Event '{ev.Id}' has an invalid stick ID.");
                if (ev.Minute < 0L)
                    return Invalid($"Event '{ev.Id}' has negative minute {ev.Minute}.");
                if (ev.Kind != EventKind.Issue && ev.Kind != EventKind.Return)
                    return Invalid($"Event '{ev.Id}' has an undefined kind.");

                if (ev.Kind == EventKind.Issue)
                {
                    if (!IsValidId(ev.ModelId) || !deposits.ContainsKey(ev.ModelId))
                        return Invalid($"Issue event '{ev.Id}' references unknown model '{ev.ModelId}'.");
                    if (sticks.ContainsKey(ev.StickId))
                        return Invalid($"Duplicate issue for stick '{ev.StickId}'.");
                    sticks.Add(ev.StickId, new StickState { ModelId = ev.ModelId, DepositGrosze = deposits[ev.ModelId] });
                }
                else
                {
                    if (ev.DamageGrosze < 0L)
                        return Invalid($"Return event '{ev.Id}' has negative damage {ev.DamageGrosze}.");
                }

                order[i] = i;
            }

            // Odwołania zwrotów sprawdzane po zebraniu wszystkich wydań (kolejność wejścia
            // nie musi być czasowa).
            for (int i = 0; i < events.Count; i++)
            {
                var ev = events[i];
                if (ev.Kind == EventKind.Return && !sticks.ContainsKey(ev.StickId))
                    return Invalid($"Return event '{ev.Id}' references unknown stick '{ev.StickId}'.");
            }

            // Zachowanie kolejności zdarzeń: rosnąco po minucie, remisy tej samej minuty
            // w kolejności wejścia (stabilne po indeksie wejściowym).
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
                var state = sticks[ev.StickId];
                if (ev.Kind == EventKind.Issue)
                {
                    state.IssuedApplied = true;
                }
                else
                {
                    if (!state.IssuedApplied)
                        return Invalid($"Return event '{ev.Id}' precedes the issue of stick '{ev.StickId}' within the settlement window.");
                    if (state.Returned)
                        return Invalid($"Repeated return of stick '{ev.StickId}' rejected (event '{ev.Id}').");

                    state.Returned = true;
                    state.ReturnMinute = ev.Minute;
                    state.ReturnEventId = ev.Id;
                    state.DamageGrosze = ev.DamageGrosze;
                }
            }

            var settlements = new List<StickSettlement>();
            long totalIssued = 0L;
            long totalReturned = 0L;
            long totalDeposit = 0L;
            long totalReleased = 0L;
            long totalRetained = 0L;
            long totalWithheld = 0L;

            foreach (var pair in sticks)
            {
                var state = pair.Value;
                if (!state.IssuedApplied)
                    continue;

                // Potrącenie ograniczone do kaucji: min(koszt, kaucja) bez przepełnienia.
                long withheld = 0L;
                long released = 0L;
                long retained = state.DepositGrosze;
                if (state.Returned)
                {
                    withheld = state.DamageGrosze >= state.DepositGrosze ? state.DepositGrosze : state.DamageGrosze;
                    released = state.DepositGrosze - withheld;
                    retained = 0L;
                }

                if (!TryAdd(totalIssued, 1L, out totalIssued) ||
                    (state.Returned && !TryAdd(totalReturned, 1L, out totalReturned)) ||
                    !TryAdd(totalDeposit, state.DepositGrosze, out totalDeposit) ||
                    !TryAdd(totalReleased, released, out totalReleased) ||
                    !TryAdd(totalRetained, retained, out totalRetained) ||
                    !TryAdd(totalWithheld, withheld, out totalWithheld))
                {
                    return Invalid("Deposit totals overflow long.");
                }

                settlements.Add(new StickSettlement(
                    pair.Key,
                    state.ModelId,
                    state.DepositGrosze,
                    state.Returned,
                    state.ReturnMinute,
                    state.ReturnEventId,
                    state.DamageGrosze,
                    withheld,
                    released,
                    retained));
            }

            settlements.Sort((a, b) => string.CompareOrdinal(a.StickId, b.StickId));

            // Zachowanie sumy: zwolniona + zatrzymana + potrącenia == suma kaucji wydanych kijów.
            bool sumConserved =
                TryAdd(totalReleased, totalRetained, out long releasedRetained) &&
                TryAdd(releasedRetained, totalWithheld, out long all) &&
                all == totalDeposit;
            if (!sumConserved)
                return Invalid("Sum conservation check failed (released + retained + withheld != total deposit).");

            return new Result(fit.Status, Array.Empty<CargoFit.Feature>(), Outcome.Settled, null,
                new Report(settleMinute, settlements, totalIssued, totalReturned,
                    totalDeposit, totalReleased, totalRetained, totalWithheld,
                    sumConserved, eventsApplied, eventsIgnored));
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
