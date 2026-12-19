using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class PuzzleDepotCrates
    {
        public readonly struct Crate
        {
            public readonly string Id, InitialHolder;
            public Crate(string id, string initialHolder)
            {
                Id = id;
                InitialHolder = initialHolder;
            }
        }

        public readonly struct Transfer
        {
            public readonly string CrateId, From, To;
            public readonly long Minute;
            public Transfer(string crateId, string from, string to, long minute)
            {
                CrateId = crateId;
                From = from;
                To = to;
                Minute = minute;
            }
        }

        public sealed class Report
        {
            public IReadOnlyList<(Transfer Event, bool Accepted)> History { get; }
            public IReadOnlyList<(string CrateId, string Holder, long? MinutesSinceTransfer)> States { get; }

            internal Report(List<(Transfer, bool)> history, List<(string, string, long?)> states)
            {
                History = history.AsReadOnly();
                States = states.AsReadOnly();
            }
        }

        // Chronological input, including ties in caller order. Later events are validated
        // but excluded. A null age means no accepted transfer by inspection time.
        public static (CargoFit.Verdict Status, Report Result) Inspect(
            CargoFit.Feature? declared, IEnumerable<string> holders, IEnumerable<Crate> crates,
            IEnumerable<Transfer> transfers, long inspectionMinute)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible) return (fit.Status, null);

            if (inspectionMinute < 0) throw new ArgumentOutOfRangeException(nameof(inspectionMinute));
            if (holders == null) throw new ArgumentNullException(nameof(holders));
            if (crates == null) throw new ArgumentNullException(nameof(crates));
            if (transfers == null) throw new ArgumentNullException(nameof(transfers));

            var known = new HashSet<string>(StringComparer.Ordinal);
            foreach (string id in holders)
                if (string.IsNullOrWhiteSpace(id) || !known.Add(id))
                    throw new ArgumentException("Invalid or duplicate holder ID.", nameof(holders));

            var current = new SortedDictionary<string, (string Holder, long? Last)>(StringComparer.Ordinal);
            foreach (var crate in crates)
            {
                if (string.IsNullOrWhiteSpace(crate.Id) || !known.Contains(crate.InitialHolder)
                    || current.ContainsKey(crate.Id))
                    throw new ArgumentException("Invalid crate definition or duplicate ID.", nameof(crates));
                current.Add(crate.Id, (crate.InitialHolder, null));
            }

            var history = new List<(Transfer, bool)>();
            long previous = 0;
            foreach (var transfer in transfers)
            {
                if (transfer.Minute < previous || string.IsNullOrWhiteSpace(transfer.CrateId)
                    || !current.TryGetValue(transfer.CrateId, out var state)
                    || !known.Contains(transfer.From) || !known.Contains(transfer.To)
                    || transfer.From == transfer.To)
                    throw new ArgumentException("Invalid transfer or time order.", nameof(transfers));

                previous = transfer.Minute;
                if (transfer.Minute > inspectionMinute) continue;

                bool accepted = state.Holder == transfer.From;
                history.Add((transfer, accepted));
                if (accepted) current[transfer.CrateId] = (transfer.To, transfer.Minute);
            }

            var states = new List<(string, string, long?)>(current.Count);
            foreach (var pair in current)
                states.Add((pair.Key, pair.Value.Holder, checked(inspectionMinute - pair.Value.Last)));
            return (fit.Status, new Report(history, states));
        }
    }
}
