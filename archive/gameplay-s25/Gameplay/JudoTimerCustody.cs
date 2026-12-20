using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace Game.Gameplay
{
    public static class JudoTimerCustody
    {
        public enum Equipment { Timer, PenaltyBoard }
        public enum Outcome { Complete, InvalidData, SenderMismatch }

        public sealed class Result
        {
            public Outcome Status { get; }
            // Zero-based transfer index, null for success or invalid initial data.
            public int? ErrorIndex { get; }
            public IReadOnlyDictionary<string, (Equipment Kind, string Location)> Positions { get; }

            internal Result(Outcome status, int? index = null,
                SortedDictionary<string, (Equipment Kind, string Location)> positions = null)
            {
                Status = status;
                ErrorIndex = index;
                if (positions != null)
                    Positions = new ReadOnlyDictionary<string, (Equipment, string)>(positions);
            }
        }

        // Locations are scenario IDs for the vehicle, halls and base.
        // Replay in input order. A decreasing minute is a malformed log.
        public static (CargoFit.Verdict Fit, Result Report) Replay(
            CargoFit.Feature? declared, IReadOnlyList<string> locations,
            IReadOnlyList<(string Id, Equipment Kind, string Location)> manifest,
            IReadOnlyList<(long Minute, string Id, string From, string To)> transfers)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return (fit, null);

            if (locations == null || locations.Count == 0 || manifest == null || transfers == null)
                return (fit, new Result(Outcome.InvalidData));

            var known = new HashSet<string>(StringComparer.Ordinal);
            foreach (var location in locations)
                if (!ValidId(location) || !known.Add(location))
                    return (fit, new Result(Outcome.InvalidData));

            var positions = new SortedDictionary<string, (Equipment Kind, string Location)>(
                StringComparer.Ordinal);
            foreach (var item in manifest)
            {
                if (!ValidId(item.Id) || positions.ContainsKey(item.Id) || !known.Contains(item.Location) ||
                    (item.Kind != Equipment.Timer && item.Kind != Equipment.PenaltyBoard))
                    return (fit, new Result(Outcome.InvalidData));

                positions.Add(item.Id, (item.Kind, item.Location));
            }

            long previousMinute = 0;
            for (int i = 0; i < transfers.Count; i++)
            {
                var move = transfers[i];
                if (move.Minute < previousMinute || move.Id == null ||
                    !positions.TryGetValue(move.Id, out var item) ||
                    !known.Contains(move.From) || !known.Contains(move.To) || move.From == move.To)
                    return (fit, new Result(Outcome.InvalidData, i));

                if (item.Location != move.From)
                    return (fit, new Result(Outcome.SenderMismatch, i, positions));

                positions[move.Id] = (item.Kind, move.To);
                previousMinute = move.Minute;
            }

            return (fit, new Result(Outcome.Complete, null, positions));
        }

        private static bool ValidId(string id) =>
            !string.IsNullOrWhiteSpace(id) && id == id.Trim();
    }
}
