using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class ReceiptSealTrail
    {
        public enum Status
        {
            Unknown, Incompatible, InvalidInput, BrokenTrail, MissingReading, Mismatch, Match
        }

        public readonly struct Change
        {
            public readonly long SimSeconds;
            public readonly string OldId, NewId;
            public readonly bool Authorized;

            public Change(long simSeconds, string oldId, string newId, bool authorized)
            {
                SimSeconds = simSeconds;
                OldId = oldId;
                NewId = newId;
                Authorized = authorized;
            }
        }

        // ExpectedId is the last verified seal. EventIndex refers to the original input.
        public readonly struct Result
        {
            public readonly Status Outcome;
            public readonly string ExpectedId;
            public readonly int? EventIndex;

            internal Result(Status outcome, string expectedId = null, int? eventIndex = null)
            {
                Outcome = outcome;
                ExpectedId = expectedId;
                EventIndex = eventIndex;
            }
        }

        // One delivery. Equal timestamps preserve document order.
        public static Result Check(CargoFit.Feature? declared, string initialId,
            IReadOnlyList<Change> changes, string reading, int maxChanges)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status == CargoFit.Verdict.Unknown) return new Result(Status.Unknown);
            if (fit.Status != CargoFit.Verdict.Compatible) return new Result(Status.Incompatible);

            if (string.IsNullOrWhiteSpace(initialId) || changes == null ||
                maxChanges < 0 || changes.Count > maxChanges)
                return new Result(Status.InvalidInput);

            var order = new int[changes.Count];
            for (int i = 0; i < order.Length; i++) order[i] = i;
            Array.Sort(order, (a, b) =>
            {
                int time = changes[a].SimSeconds.CompareTo(changes[b].SimSeconds);
                return time != 0 ? time : a.CompareTo(b);
            });

            string current = initialId;
            foreach (int i in order)
            {
                Change change = changes[i];
                if (change.SimSeconds < 0 || string.IsNullOrWhiteSpace(change.OldId) ||
                    string.IsNullOrWhiteSpace(change.NewId) ||
                    StringComparer.Ordinal.Equals(change.OldId, change.NewId))
                    return new Result(Status.InvalidInput, current, i);

                if (!change.Authorized || !StringComparer.Ordinal.Equals(current, change.OldId))
                    return new Result(Status.BrokenTrail, current, i);

                current = change.NewId;
            }

            if (string.IsNullOrWhiteSpace(reading)) return new Result(Status.MissingReading, current);
            return new Result(StringComparer.Ordinal.Equals(current, reading)
                ? Status.Match : Status.Mismatch, current);
        }
    }
}
