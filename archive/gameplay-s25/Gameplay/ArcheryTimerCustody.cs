using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace Game.Gameplay
{
    public static class ArcheryTimerCustody
    {
        public enum Outcome { Blocked, InvalidData, SenderMismatch, Completed }

        public sealed class Result
        {
            public CargoFit.Verdict Fit { get; }
            public Outcome Status { get; }
            // Zero-based transfer index, null for errors outside the journal or success.
            public int? ErrorIndex { get; }
            public IReadOnlyDictionary<string, string> Locations { get; }

            internal Result(CargoFit.Verdict fit, Outcome status, int? index = null,
                SortedDictionary<string, string> locations = null)
            {
                Fit = fit;
                Status = status;
                ErrorIndex = index;
                Locations = locations == null ? null : new ReadOnlyDictionary<string, string>(locations);
            }
        }

        // locationIds lists the vehicle, lanes and base. Transfers must be chronological.
        public static Result Replay(CargoFit.Feature? declared, IReadOnlyList<string> locationIds,
            IReadOnlyList<(string Timer, string Location)> manifest,
            IReadOnlyList<(long Minute, string Timer, string From, string To)> transfers)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return new Result(fit, Outcome.Blocked);
            if (locationIds == null || manifest == null || transfers == null)
                return new Result(fit, Outcome.InvalidData);

            var known = new HashSet<string>(StringComparer.Ordinal);
            foreach (var id in locationIds)
                if (string.IsNullOrWhiteSpace(id) || !known.Add(id))
                    return new Result(fit, Outcome.InvalidData);

            var state = new SortedDictionary<string, string>(StringComparer.Ordinal);
            foreach (var item in manifest)
            {
                if (string.IsNullOrWhiteSpace(item.Timer) || !known.Contains(item.Location) ||
                    state.ContainsKey(item.Timer))
                    return new Result(fit, Outcome.InvalidData);
                state.Add(item.Timer, item.Location);
            }

            long previous = 0;
            for (int i = 0; i < transfers.Count; i++)
            {
                var move = transfers[i];
                if (move.Minute < previous || move.Timer == null ||
                    !state.TryGetValue(move.Timer, out var current) ||
                    !known.Contains(move.From) || !known.Contains(move.To) || move.From == move.To)
                    return new Result(fit, Outcome.InvalidData, i);

                if (current != move.From)
                    return new Result(fit, Outcome.SenderMismatch, i, state);

                state[move.Timer] = move.To;
                previous = move.Minute;
            }
            return new Result(fit, Outcome.Completed, null, state);
        }
    }
}
