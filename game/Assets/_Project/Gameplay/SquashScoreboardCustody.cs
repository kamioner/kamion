using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace Game.Gameplay
{
    public static class SquashScoreboardCustody
    {
        public enum Outcome { Completed, InvalidData, SenderMismatch }

        public sealed class Result
        {
            public Outcome Status { get; }
            // Zero-based input index. No event is implicated on success or invalid setup.
            public int? ErrorIndex { get; }
            public IReadOnlyDictionary<string, string> Locations { get; }

            internal Result(Outcome status, int? index, SortedDictionary<string, string> locations)
            {
                Status = status;
                ErrorIndex = index;
                Locations = locations == null ? null : new ReadOnlyDictionary<string, string>(locations);
            }
        }

        // Holder IDs cover the vehicle, base and clubs. Events must be chronological.
        public static (CargoFit.Verdict Verdict, Result State) Replay(
            CargoFit.Feature? declared, IReadOnlyList<string> holders,
            IReadOnlyList<(string Board, string Holder)> manifest,
            IReadOnlyList<(long Minute, string Board, string From, string To)> transfers)
        {
            var verdict = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (verdict != CargoFit.Verdict.Compatible)
                return (verdict, null);

            var invalidSetup = new Result(Outcome.InvalidData, null, null);
            if (holders == null || manifest == null || transfers == null)
                return (verdict, invalidSetup);

            var known = new HashSet<string>(StringComparer.Ordinal);
            foreach (string id in holders)
                if (string.IsNullOrWhiteSpace(id) || !known.Add(id))
                    return (verdict, invalidSetup);

            var locations = new SortedDictionary<string, string>(StringComparer.Ordinal);
            foreach (var entry in manifest)
            {
                if (string.IsNullOrWhiteSpace(entry.Board) || !known.Contains(entry.Holder) ||
                    locations.ContainsKey(entry.Board))
                    return (verdict, invalidSetup);
                locations.Add(entry.Board, entry.Holder);
            }

            long previousMinute = 0;
            for (int i = 0; i < transfers.Count; i++)
            {
                var move = transfers[i];
                if (move.Minute < previousMinute || string.IsNullOrWhiteSpace(move.Board) ||
                    !locations.TryGetValue(move.Board, out string current) ||
                    !known.Contains(move.From) || !known.Contains(move.To) || move.From == move.To)
                    return (verdict, new Result(Outcome.InvalidData, i, locations));

                if (current != move.From)
                    return (verdict, new Result(Outcome.SenderMismatch, i, locations));

                locations[move.Board] = move.To;
                previousMinute = move.Minute;
            }

            return (verdict, new Result(Outcome.Completed, null, locations));
        }
    }
}
