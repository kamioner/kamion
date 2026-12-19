using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class PotteryRunCustody
    {
        public enum Operation { Issue, Return }
        public enum Outcome { Complete, InvalidData, IllegalOperation }

        public sealed class Result
        {
            public Outcome Status { get; }
            // Zero-based index in the original log. Null for success or invalid definitions.
            public int? FailureIndex { get; }
            public IReadOnlyList<(string Workshop, string Tray, bool AtOwner)> State { get; }

            internal Result(Outcome status, int? index,
                IReadOnlyList<(string Workshop, string Tray, bool AtOwner)> state)
            {
                Status = status;
                FailureIndex = index;
                State = state;
            }
        }

        public static (CargoFit.Verdict Fit, Result Result) Replay(
            CargoFit.Feature? declared, IReadOnlyList<string> workshops,
            IReadOnlyList<(string Tray, string Owner)> trays,
            IReadOnlyList<(string Tray, string Workshop, Operation Action)> log)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return (fit, null);

            var invalid = new Result(Outcome.InvalidData, null, null);
            if (workshops == null || trays == null || log == null)
                return (fit, invalid);

            var known = new HashSet<string>(StringComparer.Ordinal);
            foreach (var id in workshops)
                if (string.IsNullOrWhiteSpace(id) || !known.Add(id))
                    return (fit, invalid);

            var owners = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (var tray in trays)
                if (string.IsNullOrWhiteSpace(tray.Tray) || !known.Contains(tray.Owner) ||
                    !owners.TryAdd(tray.Tray, tray.Owner))
                    return (fit, invalid);

            // Membership represents custody directly, without quantity arithmetic.
            var issued = new HashSet<string>(StringComparer.Ordinal);
            Result Snapshot(Outcome status, int? index)
            {
                var state = new List<(string Workshop, string Tray, bool AtOwner)>();
                foreach (var entry in owners)
                    state.Add((entry.Value, entry.Key, !issued.Contains(entry.Key)));
                state.Sort((a, b) =>
                {
                    int order = string.CompareOrdinal(a.Workshop, b.Workshop);
                    return order != 0 ? order : string.CompareOrdinal(a.Tray, b.Tray);
                });
                return new Result(status, index, state.AsReadOnly());
            }

            for (int i = 0; i < log.Count; i++)
            {
                var e = log[i];
                if (e.Tray == null || !owners.TryGetValue(e.Tray, out var owner) ||
                    !known.Contains(e.Workshop) ||
                    (e.Action != Operation.Issue && e.Action != Operation.Return))
                    return (fit, Snapshot(Outcome.InvalidData, i));

                if (owner != e.Workshop || issued.Contains(e.Tray) == (e.Action == Operation.Issue))
                    return (fit, Snapshot(Outcome.IllegalOperation, i));

                if (e.Action == Operation.Issue)
                    issued.Add(e.Tray);
                else
                    issued.Remove(e.Tray);
            }
            return (fit, Snapshot(Outcome.Complete, null));
        }
    }
}
