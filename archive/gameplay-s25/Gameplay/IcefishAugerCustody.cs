using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace Game.Gameplay
{
    public static class IcefishAugerCustody
    {
        public enum Outcome { CargoBlocked, InvalidData, SenderMismatch, Complete }

        public sealed class Result
        {
            public CargoFit.Verdict Fit { get; }
            public Outcome Status { get; }
            // Zero-based input index, absent for errors outside the transfer log.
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

        static bool ValidId(string id) =>
            !string.IsNullOrWhiteSpace(id) && id == id.Trim();

        // Places lists all allowed IDs (vehicle, base and stands). Minutes never reset at midnight.
        public static Result Replay(CargoFit.Feature? declared, IReadOnlyList<string> places,
            IReadOnlyList<(string Auger, string Place)> manifest,
            IReadOnlyList<(long Minute, string Auger, string From, string To)> transfers)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return new Result(fit, Outcome.CargoBlocked);

            if (places == null || places.Count == 0 || manifest == null || transfers == null)
                return new Result(fit, Outcome.InvalidData);

            var known = new HashSet<string>(StringComparer.Ordinal);
            foreach (var place in places)
                if (!ValidId(place) || !known.Add(place))
                    return new Result(fit, Outcome.InvalidData);

            var state = new SortedDictionary<string, string>(StringComparer.Ordinal);
            foreach (var item in manifest)
            {
                if (!ValidId(item.Auger) || !known.Contains(item.Place) || state.ContainsKey(item.Auger))
                    return new Result(fit, Outcome.InvalidData);
                state.Add(item.Auger, item.Place);
            }

            long previous = 0;
            for (int i = 0; i < transfers.Count; i++)
            {
                var move = transfers[i];
                if (move.Minute < previous || !ValidId(move.Auger) ||
                    !known.Contains(move.From) || !known.Contains(move.To) || move.From == move.To ||
                    !state.TryGetValue(move.Auger, out var current))
                    return new Result(fit, Outcome.InvalidData, i);

                if (current != move.From)
                    return new Result(fit, Outcome.SenderMismatch, i, state);

                state[move.Auger] = move.To;
                previous = move.Minute;
            }
            return new Result(fit, Outcome.Complete, locations: state);
        }
    }
}
