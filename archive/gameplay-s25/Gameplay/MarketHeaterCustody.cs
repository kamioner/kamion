using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace Game.Gameplay
{
    // B-10313 · Gdzie są grzałki gazowe.
    // Odtwarza położenie każdej grzałki z manifestu i przekazań między autem,
    // stoiskami i bazą. Czas w ciągłych minutach symulacji; zdarzenia w tej samej
    // minucie rozstrzyga kolejność wejścia. Przy niezgodnym nadawcy zwraca indeks
    // pierwszego błędu i ostatni poprawny stan. Minuty tylko porównuje — bez
    // arytmetyki i bez przepełnień. Wejście nie jest modyfikowane.
    public static class MarketHeaterCustody
    {
        public enum Outcome { Blocked, InvalidData, SenderMismatch, Completed }

        public readonly struct ManifestEntry
        {
            public readonly string HeaterId;
            public readonly string LocationId;

            public ManifestEntry(string heaterId, string locationId)
            {
                HeaterId = heaterId;
                LocationId = locationId;
            }
        }

        public readonly struct Transfer
        {
            public readonly long Minute;
            public readonly string HeaterId;
            public readonly string FromId;
            public readonly string ToId;

            public Transfer(long minute, string heaterId, string fromId, string toId)
            {
                Minute = minute;
                HeaterId = heaterId;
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
            // Present only after a completed replay or a sender mismatch.
            // Enumerated by heater ID ordinal.
            public IReadOnlyDictionary<string, string> Locations { get; }

            internal Result(CargoFit.Verdict fit, Outcome status, int? index = null,
                SortedDictionary<string, string> locations = null)
            {
                Fit = fit;
                Status = status;
                ErrorIndex = index;
                Locations = locations == null
                    ? null
                    : new ReadOnlyDictionary<string, string>(locations);
            }
        }

        static bool ValidId(string id) =>
            !string.IsNullOrWhiteSpace(id) && id == id.Trim();

        // locationIds lists the vehicle, stalls and base. Transfers must be chronological.
        public static Result Replay(
            CargoFit.Feature? declared,
            IReadOnlyList<string> locationIds,
            IReadOnlyList<ManifestEntry> manifest,
            IReadOnlyList<Transfer> transfers)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return new Result(fit, Outcome.Blocked);

            if (locationIds == null || manifest == null || transfers == null)
                return new Result(fit, Outcome.InvalidData);

            var known = new HashSet<string>(StringComparer.Ordinal);
            foreach (var id in locationIds)
                if (!ValidId(id) || !known.Add(id))
                    return new Result(fit, Outcome.InvalidData);

            var state = new SortedDictionary<string, string>(StringComparer.Ordinal);
            foreach (var item in manifest)
            {
                if (!ValidId(item.HeaterId) || !ValidId(item.LocationId) ||
                    !known.Contains(item.LocationId) || state.ContainsKey(item.HeaterId))
                    return new Result(fit, Outcome.InvalidData);
                state.Add(item.HeaterId, item.LocationId);
            }

            // Equal minutes keep input order. Time must not go backwards.
            long previous = 0;
            for (int i = 0; i < transfers.Count; i++)
            {
                var move = transfers[i];
                if (move.Minute < previous || !ValidId(move.HeaterId) ||
                    !state.TryGetValue(move.HeaterId, out var current) ||
                    !ValidId(move.FromId) || !ValidId(move.ToId) ||
                    !known.Contains(move.FromId) || !known.Contains(move.ToId) ||
                    move.FromId == move.ToId)
                    return new Result(fit, Outcome.InvalidData, i);

                if (current != move.FromId)
                    return new Result(fit, Outcome.SenderMismatch, i, state);

                state[move.HeaterId] = move.ToId;
                previous = move.Minute;
            }

            return new Result(fit, Outcome.Completed, null, state);
        }
    }
}
