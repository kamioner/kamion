using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace Game.Gameplay
{
    public static class DartsScoreLedCustody
    {
        public enum Outcome { Complete, InvalidData, SenderMismatch }

        public sealed class Result
        {
            public Outcome Status { get; }
            // Zero-based transfer index, null for success or invalid setup.
            public int? ErrorIndex { get; }
            public IReadOnlyDictionary<string, string> Locations { get; }

            internal Result(Outcome status, int? index, SortedDictionary<string, string> state)
            {
                Status = status;
                ErrorIndex = index;
                Locations = state == null ? null : new ReadOnlyDictionary<string, string>(state);
            }
        }

        // Location IDs include vehicle, base and stations. Consume the chronological
        // log in input order and stop before applying the first faulty transfer.
        public static (CargoFit.Verdict Fit, Result Result) Replay(
            CargoFit.Feature? declared, IReadOnlyList<string> locationIds,
            IReadOnlyList<(string Board, string Location)> manifest,
            IReadOnlyList<(long Minute, string Board, string From, string To)> transfers)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return (fit, null);

            var invalid = new Result(Outcome.InvalidData, null, null);
            if (locationIds == null || manifest == null || transfers == null)
                return (fit, invalid);

            var known = new HashSet<string>(StringComparer.Ordinal);
            foreach (var id in locationIds)
                if (string.IsNullOrWhiteSpace(id) || !known.Add(id))
                    return (fit, invalid);

            var state = new SortedDictionary<string, string>(StringComparer.Ordinal);
            foreach (var item in manifest)
            {
                if (string.IsNullOrWhiteSpace(item.Board) || !known.Contains(item.Location) ||
                    state.ContainsKey(item.Board))
                    return (fit, invalid);
                state.Add(item.Board, item.Location);
            }

            long previous = 0;
            for (int i = 0; i < transfers.Count; i++)
            {
                var move = transfers[i];
                if (move.Minute < previous || string.IsNullOrWhiteSpace(move.Board) ||
                    !state.TryGetValue(move.Board, out var current) ||
                    !known.Contains(move.From) || !known.Contains(move.To) || move.From == move.To)
                    return (fit, new Result(Outcome.InvalidData, i, null));

                if (current != move.From)
                    return (fit, new Result(Outcome.SenderMismatch, i, state));

                state[move.Board] = move.To;
                previous = move.Minute;
            }

            return (fit, new Result(Outcome.Complete, null, state));
        }
    }
}
