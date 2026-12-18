using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class ApiarySample
    {
        public enum Status { Unknown, Incompatible, InvalidData, NoneAccepted, Accepted }
        public enum Decision { Missing, Conflict, AboveLimit, Accepted }

        public readonly struct Reading
        {
            public readonly string DrumId;
            public readonly long Minute;
            public readonly int MoisturePermille;

            public Reading(string drumId, long minute, int moisturePermille)
            {
                DrumId = drumId;
                Minute = minute;
                MoisturePermille = moisturePermille;
            }
        }

        public readonly struct DrumResult
        {
            public readonly string DrumId;
            public readonly Decision Decision;
            public readonly long? Minute;
            public readonly int? MoisturePermille;
            public readonly int LateCount;

            internal DrumResult(string id, Decision decision, long? minute, int? moisture, int late)
            {
                DrumId = id;
                Decision = decision;
                Minute = minute;
                MoisturePermille = moisture;
                LateCount = late;
            }
        }

        private sealed class Latest
        {
            public long? Minute;
            public int? Moisture;
            public int LateCount;
        }

        // Accepted means at least one drum qualifies. Only its individual decision permits receipt.
        public static (Status Status, IReadOnlyList<DrumResult> Drums) Evaluate(
            CargoFit.Feature? declared, IReadOnlyList<string> drumIds,
            IReadOnlyList<Reading> readings, long receiptMinute, int limitPermille)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return (fit == CargoFit.Verdict.Unknown ? Status.Unknown : Status.Incompatible,
                    Array.Empty<DrumResult>());

            var invalid = (Status.InvalidData, Array.Empty<DrumResult>());
            if (drumIds == null || drumIds.Count == 0 || readings == null ||
                receiptMinute < 0 || !ValidPermille(limitPermille))
                return invalid;

            var drums = new SortedDictionary<string, Latest>(StringComparer.Ordinal);
            foreach (string id in drumIds)
            {
                if (string.IsNullOrWhiteSpace(id) || drums.ContainsKey(id)) return invalid;
                drums.Add(id, new Latest());
            }

            foreach (var reading in readings)
            {
                if (reading.DrumId == null || !drums.TryGetValue(reading.DrumId, out var latest) ||
                    reading.Minute < 0 || !ValidPermille(reading.MoisturePermille))
                    return invalid;

                if (reading.Minute > receiptMinute)
                {
                    if (latest.LateCount == int.MaxValue) return invalid;
                    latest.LateCount++;
                }
                else if (!latest.Minute.HasValue || reading.Minute > latest.Minute)
                {
                    latest.Minute = reading.Minute;
                    latest.Moisture = reading.MoisturePermille;
                }
                else if (reading.Minute == latest.Minute && reading.MoisturePermille != latest.Moisture)
                {
                    // A conflicting minute stays ambiguous until superseded by a newer sample.
                    latest.Moisture = null;
                }
            }

            var results = new List<DrumResult>(drums.Count);
            var status = Status.NoneAccepted;
            foreach (var pair in drums)
            {
                var last = pair.Value;
                var decision = !last.Minute.HasValue ? Decision.Missing :
                    !last.Moisture.HasValue ? Decision.Conflict :
                    last.Moisture > limitPermille ? Decision.AboveLimit : Decision.Accepted;
                if (decision == Decision.Accepted) status = Status.Accepted;
                results.Add(new DrumResult(pair.Key, decision, last.Minute, last.Moisture, last.LateCount));
            }
            return (status, results.AsReadOnly());
        }

        private static bool ValidPermille(int value) => value >= 0 && value <= 1000;
    }
}
