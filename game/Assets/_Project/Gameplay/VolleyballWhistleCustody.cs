using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace Game.Gameplay
{
    public static class VolleyballWhistleCustody
    {
        public enum Outcome { Blocked, InvalidData, SenderMismatch, Completed }

        public sealed class Result
        {
            public CargoFit.Verdict Fit { get; }
            public Outcome Status { get; }
            // Zero-based input index, absent for errors outside the transfer log.
            public int? ErrorIndex { get; }
            // Available only on completion or sender mismatch. Enumerated by ordinal ID.
            public IReadOnlyDictionary<string, string> Locations { get; }

            internal Result(CargoFit.Verdict fit, Outcome status, int? index = null,
                SortedDictionary<string, string> locations = null)
            {
                Fit = fit;
                Status = status;
                ErrorIndex = index;
                if (locations != null)
                    Locations = new ReadOnlyDictionary<string, string>(locations);
            }
        }

        private static bool ValidId(string id) =>
            !string.IsNullOrWhiteSpace(id) && id == id.Trim();

        // Location IDs for the vehicle, halls and base share one scenario registry.
        public static Result Replay(CargoFit.Feature? declared, IReadOnlyList<string> places,
            IReadOnlyList<(string Whistle, string Place)> manifest,
            IReadOnlyList<(long Minute, string Whistle, string From, string To)> transfers)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return new Result(fit, Outcome.Blocked);

            if (places == null || manifest == null || transfers == null)
                return new Result(fit, Outcome.InvalidData);

            var known = new HashSet<string>(StringComparer.Ordinal);
            foreach (var place in places)
                if (!ValidId(place) || !known.Add(place))
                    return new Result(fit, Outcome.InvalidData);

            var state = new SortedDictionary<string, string>(StringComparer.Ordinal);
            foreach (var item in manifest)
            {
                if (!ValidId(item.Whistle) || !known.Contains(item.Place) ||
                    state.ContainsKey(item.Whistle))
                    return new Result(fit, Outcome.InvalidData);
                state.Add(item.Whistle, item.Place);
            }

            // Compare minutes directly, including long.MaxValue. Never reorder equal times.
            long previous = 0;
            for (int i = 0; i < transfers.Count; i++)
            {
                var move = transfers[i];
                if (move.Minute < previous || !ValidId(move.Whistle) ||
                    !state.TryGetValue(move.Whistle, out var current) ||
                    !known.Contains(move.From) || !known.Contains(move.To) || move.From == move.To)
                    return new Result(fit, Outcome.InvalidData, i);

                if (current != move.From)
                    return new Result(fit, Outcome.SenderMismatch, i, state);

                state[move.Whistle] = move.To;
                previous = move.Minute;
            }
            return new Result(fit, Outcome.Completed, locations: state);
        }
    }
}
