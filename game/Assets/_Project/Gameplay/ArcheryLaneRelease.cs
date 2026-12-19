using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    // B-10210 · Otwarcie osi strzeleckiej: dla każdej osi wyznacza pierwszą minutę
    // dostępności wszystkich wymaganych kategorii sprzętu po odbiorach częściowych.
    // Dla niegotowych osi wypisuje pozostałe braki. Czas w ciągłych minutach symulacji
    // (nieujemne liczby całkowite, przedziały [od, do)). Kolejność zdarzeń w tej samej
    // minucie jest zachowana; remisy wyników rozstrzygane są po ID ordinal.
    // Wejście nie jest modyfikowane.
    public static class ArcheryLaneRelease
    {
        public enum Outcome { FitBlocked, InvalidData, Infeasible, Ready }

        public readonly struct Requirement
        {
            public readonly string CategoryId;
            public readonly long RequiredQuantity;

            public Requirement(string categoryId, long requiredQuantity)
            {
                CategoryId = categoryId;
                RequiredQuantity = requiredQuantity;
            }
        }

        public readonly struct Lane
        {
            public readonly string Id;
            public readonly IReadOnlyList<Requirement> Requirements;

            public Lane(string id, IReadOnlyList<Requirement> requirements)
            {
                Id = id;
                Requirements = requirements;
            }
        }

        public readonly struct ReceiptLine
        {
            public readonly string CategoryId;
            public readonly long Quantity;

            public ReceiptLine(string categoryId, long quantity)
            {
                CategoryId = categoryId;
                Quantity = quantity;
            }
        }

        public readonly struct Receipt
        {
            public readonly string Id;
            public readonly string LaneId;
            public readonly long Minute;
            public readonly IReadOnlyList<ReceiptLine> Lines;

            public Receipt(string id, string laneId, long minute, IReadOnlyList<ReceiptLine> lines)
            {
                Id = id;
                LaneId = laneId;
                Minute = minute;
                Lines = lines;
            }
        }

        public readonly struct Shortage
        {
            public readonly string CategoryId;
            public readonly long MissingQuantity;

            internal Shortage(string categoryId, long missingQuantity)
            {
                CategoryId = categoryId;
                MissingQuantity = missingQuantity;
            }
        }

        public sealed class LaneStatus
        {
            public readonly string LaneId;
            public readonly bool IsReady;
            public readonly long? ReadyMinute;
            public readonly IReadOnlyList<Shortage> Missing;

            internal LaneStatus(string laneId, long? readyMinute, List<Shortage> missing)
            {
                LaneId = laneId;
                IsReady = readyMinute.HasValue;
                ReadyMinute = readyMinute;
                Missing = missing.AsReadOnly();
            }
        }

        public sealed class Report
        {
            public readonly IReadOnlyList<LaneStatus> Lanes;
            public readonly IReadOnlyList<LaneStatus> Ready;
            public readonly IReadOnlyList<LaneStatus> Pending;
            public readonly int ReadyCount;
            public readonly int PendingCount;

            internal Report(
                List<LaneStatus> lanes,
                List<LaneStatus> ready,
                List<LaneStatus> pending)
            {
                Lanes = lanes.AsReadOnly();
                Ready = ready.AsReadOnly();
                Pending = pending.AsReadOnly();
                ReadyCount = ready.Count;
                PendingCount = pending.Count;
            }
        }

        private sealed class LaneState
        {
            public readonly Dictionary<string, long> Remaining;
            public int UnfulfilledCategories;
            public long? ReadyMinute;

            public LaneState(Dictionary<string, long> remaining)
            {
                Remaining = remaining;
                UnfulfilledCategories = remaining.Count;
            }
        }

        // Przed operacją dla sprzętu na paletach wywołuje CargoFit.Check(Pallets, declared).
        // Unknown i Incompatible zwracają werdykt bez wyniku (przed walidacją danych).
        // Błędne dane (null kolekcje, puste/błędne/duplikatowe ID, nieznane odwołania,
        // niepoprawne ilości lub ujemny czas) dają InvalidData bez wyniku.
        // Niegotowa oś to poprawny wynik Infeasible z listą braków dla każdej niegotowej osi.
        public static (CargoFit.Verdict Fit, Outcome Status, Report Output) Evaluate(
            CargoFit.Feature? declared,
            IReadOnlyList<Lane> lanes,
            IReadOnlyList<Receipt> receipts)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (fit.Status, Outcome.FitBlocked, null);

            if (lanes == null || receipts == null)
                return (fit.Status, Outcome.InvalidData, null);

            var states = new Dictionary<string, LaneState>(lanes.Count, StringComparer.Ordinal);
            var laneIds = new string[lanes.Count];
            for (int i = 0; i < lanes.Count; i++)
            {
                var lane = lanes[i];
                if (!IsValidId(lane.Id) || states.ContainsKey(lane.Id) ||
                    lane.Requirements == null || lane.Requirements.Count == 0)
                    return (fit.Status, Outcome.InvalidData, null);

                var remaining = new Dictionary<string, long>(lane.Requirements.Count, StringComparer.Ordinal);
                for (int j = 0; j < lane.Requirements.Count; j++)
                {
                    var req = lane.Requirements[j];
                    if (!IsValidId(req.CategoryId) || req.RequiredQuantity <= 0 ||
                        remaining.ContainsKey(req.CategoryId))
                        return (fit.Status, Outcome.InvalidData, null);
                    remaining.Add(req.CategoryId, req.RequiredQuantity);
                }

                states.Add(lane.Id, new LaneState(remaining));
                laneIds[i] = lane.Id;
            }

            var receiptIds = new HashSet<string>(StringComparer.Ordinal);
            var order = new int[receipts.Count];
            for (int i = 0; i < receipts.Count; i++)
            {
                var receipt = receipts[i];
                if (!IsValidId(receipt.Id) || !receiptIds.Add(receipt.Id) ||
                    !IsValidId(receipt.LaneId) || !states.TryGetValue(receipt.LaneId, out var state) ||
                    receipt.Minute < 0 || receipt.Lines == null || receipt.Lines.Count == 0)
                    return (fit.Status, Outcome.InvalidData, null);

                var seenCategories = new HashSet<string>(StringComparer.Ordinal);
                for (int j = 0; j < receipt.Lines.Count; j++)
                {
                    var line = receipt.Lines[j];
                    if (!IsValidId(line.CategoryId) || line.Quantity <= 0 ||
                        !seenCategories.Add(line.CategoryId) ||
                        !state.Remaining.ContainsKey(line.CategoryId))
                        return (fit.Status, Outcome.InvalidData, null);
                }

                order[i] = i;
            }

            // Sortowanie chronologiczne; w tej samej minucie zachowujemy kolejność zdarzeń na wejściu.
            Array.Sort(order, (a, b) =>
            {
                int time = receipts[a].Minute.CompareTo(receipts[b].Minute);
                return time != 0 ? time : a.CompareTo(b);
            });

            for (int k = 0; k < order.Length; k++)
            {
                var receipt = receipts[order[k]];
                var state = states[receipt.LaneId];
                for (int j = 0; j < receipt.Lines.Count; j++)
                {
                    var line = receipt.Lines[j];
                    long left = state.Remaining[line.CategoryId];
                    if (left == 0L)
                        continue;

                    // Odejmowanie zamiast sumowania chroni przed przepełnieniem nawet przy long.MaxValue.
                    long next = line.Quantity >= left ? 0L : left - line.Quantity;
                    state.Remaining[line.CategoryId] = next;
                    if (next == 0L)
                        state.UnfulfilledCategories--;
                }

                if (!state.ReadyMinute.HasValue && state.UnfulfilledCategories == 0)
                    state.ReadyMinute = receipt.Minute;
            }

            var ready = new List<LaneStatus>();
            var pending = new List<LaneStatus>();
            for (int i = 0; i < laneIds.Length; i++)
            {
                string laneId = laneIds[i];
                var state = states[laneId];
                if (state.ReadyMinute.HasValue)
                {
                    ready.Add(new LaneStatus(laneId, state.ReadyMinute.Value, new List<Shortage>()));
                    continue;
                }

                var missing = new List<Shortage>();
                foreach (var pair in state.Remaining)
                {
                    if (pair.Value > 0L)
                        missing.Add(new Shortage(pair.Key, pair.Value));
                }

                missing.Sort((a, b) => string.CompareOrdinal(a.CategoryId, b.CategoryId));
                pending.Add(new LaneStatus(laneId, null, missing));
            }

            ready.Sort((a, b) =>
            {
                int time = a.ReadyMinute.Value.CompareTo(b.ReadyMinute.Value);
                return time != 0 ? time : string.CompareOrdinal(a.LaneId, b.LaneId);
            });
            pending.Sort((a, b) => string.CompareOrdinal(a.LaneId, b.LaneId));

            var all = new List<LaneStatus>(ready.Count + pending.Count);
            all.AddRange(ready);
            all.AddRange(pending);

            var status = pending.Count == 0 ? Outcome.Ready : Outcome.Infeasible;
            return (fit.Status, status, new Report(all, ready, pending));
        }

        private static bool IsValidId(string id) =>
            !string.IsNullOrWhiteSpace(id) && string.Equals(id, id.Trim(), StringComparison.Ordinal);
    }
}
