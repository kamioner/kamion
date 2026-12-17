using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class PickupReady
    {
        public enum Status { Unknown, Incompatible, Invalid, Unconfirmed, Ready }

        public readonly struct Batch
        {
            public readonly string Id;
            // Absolute simulation minute. Null means no confirmation yet.
            public readonly long? ConfirmedMinute;

            public Batch(string id, long? confirmedMinute)
            {
                Id = id;
                ConfirmedMinute = confirmedMinute;
            }
        }

        // Scenario bounds [fromMinute, untilMinute) apply to required confirmations only.
        public static (Status State, long? Minute, string BatchId) Check(
            CargoFit.Feature? declared, IReadOnlyList<string> orderedIds,
            IReadOnlyList<Batch> batches, long fromMinute, long untilMinute)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status == CargoFit.Verdict.Unknown) return (Status.Unknown, null, null);
            if (fit.Status != CargoFit.Verdict.Compatible) return (Status.Incompatible, null, null);

            if (orderedIds == null || orderedIds.Count == 0 || batches == null ||
                fromMinute < 0 || untilMinute <= fromMinute)
                return (Status.Invalid, null, null);

            var required = new HashSet<string>(StringComparer.Ordinal);
            foreach (var id in orderedIds)
                if (string.IsNullOrWhiteSpace(id) || !required.Add(id))
                    return (Status.Invalid, null, null);

            var seen = new HashSet<string>(StringComparer.Ordinal);
            bool unconfirmed = false;
            long latest = 0;
            string decidingId = null;
            foreach (var batch in batches)
            {
                if (string.IsNullOrWhiteSpace(batch.Id)) return (Status.Invalid, null, null);
                if (!required.Contains(batch.Id)) continue;
                if (!seen.Add(batch.Id)) return (Status.Invalid, null, null);
                if (!batch.ConfirmedMinute.HasValue)
                {
                    unconfirmed = true;
                    continue;
                }

                long minute = batch.ConfirmedMinute.Value;
                if (minute < fromMinute || minute >= untilMinute)
                    return (Status.Invalid, null, null);

                if (decidingId == null || minute > latest ||
                    (minute == latest && string.CompareOrdinal(batch.Id, decidingId) < 0))
                {
                    latest = minute;
                    decidingId = batch.Id;
                }
            }

            if (unconfirmed || seen.Count != required.Count) return (Status.Unconfirmed, null, null);
            return (Status.Ready, latest, decidingId);
        }
    }
}
