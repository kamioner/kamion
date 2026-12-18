using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace Game.Gameplay
{
    public static class BikeCustodyTrail
    {
        public enum Outcome { NotEvaluated, InvalidInput, NoSolution, Success }

        public sealed class Result
        {
            public CargoFit.Verdict Fit { get; }
            public Outcome Status { get; }
            public long? FailedEvent { get; }
            public IReadOnlyDictionary<string, string> Custodians { get; }

            internal Result(CargoFit.Verdict fit, Outcome status,
                Dictionary<string, string> state = null, long? failedEvent = null)
            {
                Fit = fit;
                Status = status;
                FailedEvent = failedEvent;
                Custodians = state == null ? null : new ReadOnlyDictionary<string, string>(state);
            }
        }

        // Validate the entire input before replay. Only a valid trail yields a snapshot.
        public static Result Replay(CargoFit.Feature? declared,
            IEnumerable<(string Bike, string Custodian)> initial,
            IEnumerable<(long Number, string Bike, string From, string To)> transfers)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return new Result(fit, Outcome.NotEvaluated);

            if (initial == null || transfers == null)
                return new Result(fit, Outcome.InvalidInput);

            var state = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (var (bike, custodian) in initial)
            {
                if (string.IsNullOrWhiteSpace(bike) || string.IsNullOrWhiteSpace(custodian) ||
                    !state.TryAdd(bike, custodian))
                    return new Result(fit, Outcome.InvalidInput);
            }

            var ordered = new SortedDictionary<long, (string Bike, string From, string To)>();
            foreach (var (number, bike, from, to) in transfers)
            {
                if (number < 0 || string.IsNullOrWhiteSpace(bike) || !state.ContainsKey(bike) ||
                    string.IsNullOrWhiteSpace(from) || string.IsNullOrWhiteSpace(to) ||
                    ordered.ContainsKey(number))
                    return new Result(fit, Outcome.InvalidInput);

                ordered.Add(number, (bike, from, to));
            }

            foreach (var entry in ordered)
            {
                var (bike, from, to) = entry.Value;
                if (!string.Equals(state[bike], from, StringComparison.Ordinal))
                    return new Result(fit, Outcome.NoSolution, state, entry.Key);

                state[bike] = to;
            }

            return new Result(fit, Outcome.Success, state);
        }
    }
}
