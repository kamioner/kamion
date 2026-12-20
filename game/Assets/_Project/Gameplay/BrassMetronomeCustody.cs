using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace Game.Gameplay
{
    public static class BrassMetronomeCustody
    {
        public enum Instrument { Metronome, ReferenceFork }
        public enum Outcome { Completed, InvalidData, SenderMismatch }

        public sealed class Result
        {
            public Outcome Status { get; }
            // Zero-based input index, absent for success and errors outside the event stream.
            public int? ErrorIndex { get; }
            public IReadOnlyDictionary<string, string> Locations { get; }

            internal Result(Outcome status, int? index = null, SortedDictionary<string, string> locations = null)
            {
                Status = status;
                ErrorIndex = index;
                if (locations != null)
                    Locations = new ReadOnlyDictionary<string, string>(locations);
            }
        }

        // Location IDs include the vehicle, base and all stages, even initially empty ones.
        public static (CargoFit.Verdict Verdict, Result Result) Replay(
            CargoFit.Feature? declared,
            string[] locationIds,
            (string Id, Instrument Kind, string Location)[] manifest,
            (long Minute, string Id, string From, string To)[] transfers)
        {
            var verdict = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (verdict != CargoFit.Verdict.Compatible)
                return (verdict, null);

            (CargoFit.Verdict, Result) Invalid(int? index = null) =>
                (verdict, new Result(Outcome.InvalidData, index));

            if (locationIds == null || locationIds.Length == 0 || manifest == null || transfers == null)
                return Invalid();

            var known = new HashSet<string>(StringComparer.Ordinal);
            foreach (string id in locationIds)
                if (!ValidId(id) || !known.Add(id))
                    return Invalid();

            var locations = new SortedDictionary<string, string>(StringComparer.Ordinal);
            foreach (var item in manifest)
            {
                if (!ValidId(item.Id) || locations.ContainsKey(item.Id) || !known.Contains(item.Location) ||
                    (item.Kind != Instrument.Metronome && item.Kind != Instrument.ReferenceFork))
                    return Invalid();
                locations.Add(item.Id, item.Location);
            }

            long previousMinute = 0;
            for (int i = 0; i < transfers.Length; i++)
            {
                var move = transfers[i];
                if (move.Minute < previousMinute || move.Id == null ||
                    !locations.TryGetValue(move.Id, out string current) ||
                    !known.Contains(move.From) || !known.Contains(move.To) || move.From == move.To)
                    return Invalid(i);

                if (current != move.From)
                    return (verdict, new Result(Outcome.SenderMismatch, i, locations));

                locations[move.Id] = move.To;
                previousMinute = move.Minute;
            }

            return (verdict, new Result(Outcome.Completed, null, locations));
        }

        private static bool ValidId(string id) => !string.IsNullOrWhiteSpace(id) && id == id.Trim();
    }
}
