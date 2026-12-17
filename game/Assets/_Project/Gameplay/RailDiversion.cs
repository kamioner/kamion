using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class RailDiversion
    {
        public enum Outcome { InvalidInput, Unknown, Incompatible, NoSolution, Applied }

        public readonly struct Change
        {
            public readonly string Id, TrainId, TerminalId;
            public readonly long? ConfirmedMinute; // null = proposal only
            public readonly long PickupMeters;

            public Change(string id, string trainId, string terminalId, long? confirmedMinute, long pickupMeters)
            {
                Id = id;
                TrainId = trainId;
                TerminalId = terminalId;
                ConfirmedMinute = confirmedMinute;
                PickupMeters = pickupMeters;
            }
        }

        // Confirmation window [fromMinute, toMinute). Change IDs are unique per train.
        public static (Outcome Status, Change? Selected, long? DeltaMeters) Resolve(
            string trainId, long originalMeters, long fromMinute, long toMinute,
            IReadOnlyList<Change> changes, CargoFit.Feature? declared)
        {
            if (string.IsNullOrWhiteSpace(trainId) || originalMeters < 0 ||
                fromMinute < 0 || fromMinute >= toMinute || changes == null)
                return (Outcome.InvalidInput, null, null);

            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (fit.Status == CargoFit.Verdict.Incompatible ? Outcome.Incompatible : Outcome.Unknown,
                    null, null);

            var ids = new HashSet<(string, string)>();
            Change? best = null;
            foreach (var change in changes)
            {
                if (string.IsNullOrWhiteSpace(change.Id) || string.IsNullOrWhiteSpace(change.TrainId) ||
                    string.IsNullOrWhiteSpace(change.TerminalId) || change.PickupMeters < 0 ||
                    change.ConfirmedMinute < 0 || !ids.Add((change.TrainId, change.Id)))
                    return (Outcome.InvalidInput, null, null);

                if (change.TrainId != trainId || !(change.ConfirmedMinute is long minute) ||
                    minute < fromMinute || minute >= toMinute)
                    continue;

                if (!best.HasValue || minute > best.Value.ConfirmedMinute ||
                    (minute == best.Value.ConfirmedMinute && string.CompareOrdinal(change.Id, best.Value.Id) < 0))
                    best = change;
            }

            if (!best.HasValue) return (Outcome.NoSolution, null, null);
            // Both operands are in [0, long.MaxValue], so the signed difference fits.
            return (Outcome.Applied, best, checked(best.Value.PickupMeters - originalMeters));
        }
    }
}
