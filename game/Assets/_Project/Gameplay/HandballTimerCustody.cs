using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace Game.Gameplay
{
    // B-10113 · Piecza nad stoperami sędziowskimi.
    // Odtwarza położenie każdego stopera z manifestu początkowego i listy przekazań
    // między autem, halami i bazą. Czas w ciągłych całkowitych minutach symulacji;
    // zdarzenia w tej samej minucie rozstrzyga kolejność wejścia. Przy niezgodnym
    // nadawcy lub nieznanym ID zwraca indeks pierwszego błędu i ostatni poprawny stan.
    // Minuty są tylko porównywane. Wejście nie jest modyfikowane.
    public static class HandballTimerCustody
    {
        public enum Outcome
        {
            Blocked,
            InvalidData,
            UnknownId,
            SenderMismatch,
            Completed
        }

        public readonly struct ManifestEntry
        {
            public readonly string TimerId;
            public readonly string LocationId;

            public ManifestEntry(string timerId, string locationId)
            {
                TimerId = timerId;
                LocationId = locationId;
            }
        }

        public readonly struct Transfer
        {
            public readonly long Minute;
            public readonly string TimerId;
            public readonly string FromId;
            public readonly string ToId;

            public Transfer(long minute, string timerId, string fromId, string toId)
            {
                Minute = minute;
                TimerId = timerId;
                FromId = fromId;
                ToId = toId;
            }
        }

        public sealed class Result
        {
            public CargoFit.Verdict Fit { get; }
            public Outcome Status { get; }
            // Zero-based transfer index. Null for success, CargoFit block, or
            // invalid definitions outside the journal.
            public int? ErrorIndex { get; }
            // Present after a completed replay, a sender mismatch, or an unknown ID
            // encountered while replaying. Enumerated by timer ID ordinal.
            public IReadOnlyDictionary<string, string> Locations { get; }
            public bool HasResult => Locations != null;

            internal Result(CargoFit.Verdict fit, Outcome status, int? index = null,
                SortedDictionary<string, string> locations = null)
            {
                Fit = fit;
                Status = status;
                ErrorIndex = index;
                Locations = locations == null
                    ? null
                    : new ReadOnlyDictionary<string, string>(Clone(locations));
            }

            private static SortedDictionary<string, string> Clone(
                SortedDictionary<string, string> source)
            {
                var copy = new SortedDictionary<string, string>(StringComparer.Ordinal);
                foreach (var pair in source)
                    copy.Add(pair.Key, pair.Value);
                return copy;
            }
        }

        private static bool ValidId(string id) =>
            !string.IsNullOrWhiteSpace(id) && id == id.Trim();

        // locationIds lists the vehicle, halls and base. Transfers must be chronological.
        public static Result Replay(
            CargoFit.Feature? declared,
            IReadOnlyList<string> locationIds,
            IReadOnlyList<ManifestEntry> manifest,
            IReadOnlyList<Transfer> transfers)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return new Result(fit.Status, Outcome.Blocked);

            if (locationIds == null || manifest == null || transfers == null)
                return new Result(fit.Status, Outcome.InvalidData);

            var known = new HashSet<string>(StringComparer.Ordinal);
            foreach (var id in locationIds)
                if (!ValidId(id) || !known.Add(id))
                    return new Result(fit.Status, Outcome.InvalidData);

            var state = new SortedDictionary<string, string>(StringComparer.Ordinal);
            foreach (var item in manifest)
            {
                if (!ValidId(item.TimerId) || !ValidId(item.LocationId) ||
                    !known.Contains(item.LocationId) || state.ContainsKey(item.TimerId))
                    return new Result(fit.Status, Outcome.InvalidData);
                state.Add(item.TimerId, item.LocationId);
            }

            // Compare minutes directly, including long.MaxValue. Never reorder equal times.
            long previous = 0;
            for (int i = 0; i < transfers.Count; i++)
            {
                var move = transfers[i];
                if (move.Minute < 0L || move.Minute < previous ||
                    !ValidId(move.TimerId) || !ValidId(move.FromId) || !ValidId(move.ToId) ||
                    move.FromId == move.ToId)
                    return new Result(fit.Status, Outcome.InvalidData, i, state);

                if (!state.TryGetValue(move.TimerId, out var current) ||
                    !known.Contains(move.FromId) || !known.Contains(move.ToId))
                    return new Result(fit.Status, Outcome.UnknownId, i, state);

                if (!string.Equals(current, move.FromId, StringComparison.Ordinal))
                    return new Result(fit.Status, Outcome.SenderMismatch, i, state);

                state[move.TimerId] = move.ToId;
                previous = move.Minute;
            }

            return new Result(fit.Status, Outcome.Completed, null, state);
        }
    }
}
