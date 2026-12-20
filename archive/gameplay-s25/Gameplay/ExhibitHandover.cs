using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace Game.Gameplay
{
    public static class ExhibitHandover
    {
        public enum Outcome { Unknown, Incompatible, InvalidInput, NoSolution, Success }

        public readonly struct Transfer
        {
            public readonly string Crate, Sender, Recipient;
            public readonly long Minute;

            public Transfer(string crate, string sender, string recipient, long minute)
            {
                Crate = crate;
                Sender = sender;
                Recipient = recipient;
                Minute = minute;
            }
        }

        public readonly struct Result
        {
            public readonly Outcome Status;
            public readonly IReadOnlyDictionary<string, string> Keepers;
            public readonly Transfer? FirstBreak;
            public readonly string ExpectedSender;

            internal Result(Outcome status, Dictionary<string, string> keepers = null,
                Transfer? firstBreak = null, string expectedSender = null)
            {
                Status = status;
                Keepers = keepers == null ? null : new ReadOnlyDictionary<string, string>(keepers);
                FirstBreak = firstBreak;
                ExpectedSender = expectedSender;
            }
        }

        // Validate the full signed register. Only replay entries through the inclusive cutoff.
        public static Result Resolve(CargoFit.Feature? declared,
            IReadOnlyList<(string Crate, string Keeper)> initial,
            IReadOnlyList<Transfer> signed, long throughMinute)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status == CargoFit.Verdict.Unknown) return new Result(Outcome.Unknown);
            if (fit.Status == CargoFit.Verdict.Incompatible) return new Result(Outcome.Incompatible);

            var invalid = new Result(Outcome.InvalidInput);
            if (initial == null || signed == null || throughMinute < 0) return invalid;

            var keepers = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (var item in initial)
            {
                if (string.IsNullOrWhiteSpace(item.Crate) || string.IsNullOrWhiteSpace(item.Keeper)
                    || !keepers.TryAdd(item.Crate, item.Keeper)) return invalid;
            }

            var seen = new HashSet<(string Crate, long Minute)>();
            var history = new List<Transfer>();
            foreach (var entry in signed)
            {
                if (entry.Minute < 0 || string.IsNullOrWhiteSpace(entry.Crate)
                    || string.IsNullOrWhiteSpace(entry.Sender) || string.IsNullOrWhiteSpace(entry.Recipient)
                    || !keepers.ContainsKey(entry.Crate) || !seen.Add((entry.Crate, entry.Minute)))
                    return invalid;
                if (entry.Minute <= throughMinute) history.Add(entry);
            }

            history.Sort((a, b) =>
            {
                int order = a.Minute.CompareTo(b.Minute);
                return order != 0 ? order : string.CompareOrdinal(a.Crate, b.Crate);
            });
            foreach (var entry in history)
            {
                string expected = keepers[entry.Crate];
                if (expected != entry.Sender)
                    return new Result(Outcome.NoSolution, firstBreak: entry, expectedSender: expected);
                keepers[entry.Crate] = entry.Recipient;
            }
            return new Result(Outcome.Success, keepers);
        }
    }
}
