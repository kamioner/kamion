using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace Game.Gameplay
{
    public static class PetanqueTimerCustody
    {
        public enum Equipment { Stopwatch, DistanceGauge }
        public enum Outcome { Complete, InvalidData, SenderMismatch }

        public sealed class Result
        {
            public Outcome Status { get; }
            public int? ErrorIndex { get; }
            public IReadOnlyDictionary<string, (Equipment Kind, string Location)> Positions { get; }

            internal Result(Outcome status, int? index,
                SortedDictionary<string, (Equipment Kind, string Location)> positions)
            {
                Status = status;
                ErrorIndex = index;
                Positions = new ReadOnlyDictionary<string, (Equipment, string)>(positions);
            }
        }

        // Invalid setup has no snapshot. Event errors retain the valid prefix (zero-based index).
        public static (CargoFit.Verdict Fit, Result State) Replay(
            CargoFit.Feature? declared, string vehicle, string depot, IReadOnlyList<string> courts,
            IReadOnlyList<(string Id, Equipment Kind, string Location)> manifest,
            IReadOnlyList<(long Minute, string Id, string From, string To)> transfers)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return (fit, null);

            var positions = new SortedDictionary<string, (Equipment Kind, string Location)>(StringComparer.Ordinal);
            Result InvalidSetup() => new Result(Outcome.InvalidData, null,
                new SortedDictionary<string, (Equipment, string)>(StringComparer.Ordinal));

            var locations = new HashSet<string>(StringComparer.Ordinal);
            bool Register(string id) => ValidId(id) && locations.Add(id);
            if (courts == null || manifest == null || transfers == null ||
                !Register(vehicle) || !Register(depot))
                return (fit, InvalidSetup());

            foreach (var court in courts)
                if (!Register(court))
                    return (fit, InvalidSetup());

            foreach (var item in manifest)
            {
                if (!ValidId(item.Id) || positions.ContainsKey(item.Id) ||
                    (item.Kind != Equipment.Stopwatch && item.Kind != Equipment.DistanceGauge) ||
                    !locations.Contains(item.Location))
                    return (fit, InvalidSetup());

                positions.Add(item.Id, (item.Kind, item.Location));
            }

            long previousMinute = 0;
            for (int i = 0; i < transfers.Count; i++)
            {
                var move = transfers[i];
                if (move.Minute < previousMinute || !ValidId(move.Id) ||
                    !positions.TryGetValue(move.Id, out var item) ||
                    !locations.Contains(move.From) || !locations.Contains(move.To) || move.From == move.To)
                    return (fit, new Result(Outcome.InvalidData, i, positions));

                if (item.Location != move.From)
                    return (fit, new Result(Outcome.SenderMismatch, i, positions));

                positions[move.Id] = (item.Kind, move.To);
                previousMinute = move.Minute;
            }

            return (fit, new Result(Outcome.Complete, null, positions));
        }

        private static bool ValidId(string id) => !string.IsNullOrWhiteSpace(id) && id == id.Trim();
    }
}
