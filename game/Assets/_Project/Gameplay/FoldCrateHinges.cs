using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class FoldCrateHinges
    {
        public enum Decision { Foldable, InspectionRequired, Blocked }

        public readonly struct Reading
        {
            public readonly string Id;
            public readonly string HingeId;
            public readonly long Minute;
            public readonly bool Working;

            public Reading(string id, string hingeId, long minute, bool working)
            {
                Id = id;
                HingeId = hingeId;
                Minute = minute;
                Working = working;
            }
        }

        public sealed class Assessment
        {
            public Decision Outcome { get; }
            public IReadOnlyDictionary<string, Reading?> Latest { get; }

            internal Assessment(Decision outcome, SortedDictionary<string, Reading?> latest)
            {
                Outcome = outcome;
                Latest = new System.Collections.ObjectModel.ReadOnlyDictionary<string, Reading?>(latest);
            }
        }

        // One crate. Invalid input throws, a failed hinge is a valid assessment.
        public static (CargoFit.Verdict Status, Assessment Result) Check(
            CargoFit.Feature? declared, long pickupMinute,
            IEnumerable<string> requiredHinges, IEnumerable<Reading> readings)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (fit.Status, null);

            if (pickupMinute < 0) throw new ArgumentOutOfRangeException(nameof(pickupMinute));
            if (requiredHinges == null) throw new ArgumentNullException(nameof(requiredHinges));
            if (readings == null) throw new ArgumentNullException(nameof(readings));

            var latest = new SortedDictionary<string, Reading?>(StringComparer.Ordinal);
            foreach (string id in requiredHinges)
            {
                if (!ValidId(id) || latest.ContainsKey(id))
                    throw new ArgumentException("Invalid or duplicate hinge ID.", nameof(requiredHinges));
                latest.Add(id, null);
            }
            if (latest.Count == 0)
                throw new ArgumentException("At least one hinge is required.", nameof(requiredHinges));

            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (var reading in readings)
            {
                if (!ValidId(reading.Id) || !seen.Add(reading.Id))
                    throw new ArgumentException("Invalid or duplicate reading ID.", nameof(readings));
                if (!ValidId(reading.HingeId) || !latest.TryGetValue(reading.HingeId, out var previous))
                    throw new ArgumentException("Unknown hinge ID.", nameof(readings));
                if (reading.Minute < 0) throw new ArgumentOutOfRangeException(nameof(readings));
                if (reading.Minute > pickupMinute) continue;

                // Include pickup itself without adding one to a potentially maximal minute.
                if (!previous.HasValue || reading.Minute > previous.Value.Minute ||
                    (reading.Minute == previous.Value.Minute &&
                     string.CompareOrdinal(reading.Id, previous.Value.Id) < 0))
                    latest[reading.HingeId] = reading;
            }

            var outcome = Decision.Foldable;
            foreach (var reading in latest.Values)
            {
                if (!reading.HasValue)
                    outcome = Decision.InspectionRequired;
                else if (!reading.Value.Working)
                {
                    outcome = Decision.Blocked;
                    break;
                }
            }
            return (fit.Status, new Assessment(outcome, latest));
        }

        private static bool ValidId(string id) =>
            !string.IsNullOrWhiteSpace(id) && id == id.Trim();
    }
}
