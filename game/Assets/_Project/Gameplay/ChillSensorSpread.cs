using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class ChillSensorSpread
    {
        public enum Status { Unknown, Incompatible, InvalidInput, InsufficientSensors, Measured }

        public readonly struct Reading
        {
            public readonly string Id;
            public readonly int TenthsC;

            public Reading(string id, int tenthsC)
            {
                Id = id;
                TenthsC = tenthsC;
            }
        }

        public readonly struct Measurement
        {
            public readonly Reading Coldest;
            public readonly Reading Warmest;
            public readonly long SpreadTenthsC;
            public readonly long ExcessTenthsC;
            public bool ExceedsTolerance => ExcessTenthsC > 0;

            internal Measurement(Reading coldest, Reading warmest, int toleranceTenthsC)
            {
                Coldest = coldest;
                Warmest = warmest;
                SpreadTenthsC = (long)warmest.TenthsC - coldest.TenthsC;
                ExcessTenthsC = Math.Max(0L, SpreadTenthsC - toleranceTenthsC);
            }
        }

        // One compartment per call. All readings belong to the same simulation second.
        public static (Status State, Measurement? Value) Evaluate(
            CargoFit.Feature? declared, long simulationSecond, int toleranceTenthsC,
            IReadOnlyList<Reading> readings)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Refrigeration, declared);
            if (fit.Status == CargoFit.Verdict.Incompatible) return (Status.Incompatible, null);
            if (fit.Status != CargoFit.Verdict.Compatible) return (Status.Unknown, null);
            if (simulationSecond < 0 || toleranceTenthsC < 0 || readings == null)
                return (Status.InvalidInput, null);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            Reading coldest = default, warmest = default;
            foreach (var reading in readings)
            {
                if (string.IsNullOrWhiteSpace(reading.Id) || !ids.Add(reading.Id))
                    return (Status.InvalidInput, null);

                if (ids.Count == 1 || reading.TenthsC < coldest.TenthsC ||
                    (reading.TenthsC == coldest.TenthsC && string.CompareOrdinal(reading.Id, coldest.Id) < 0))
                    coldest = reading;
                if (ids.Count == 1 || reading.TenthsC > warmest.TenthsC ||
                    (reading.TenthsC == warmest.TenthsC && string.CompareOrdinal(reading.Id, warmest.Id) < 0))
                    warmest = reading;
            }

            if (ids.Count < 2) return (Status.InsufficientSensors, null);
            return (Status.Measured, new Measurement(coldest, warmest, toleranceTenthsC));
        }
    }
}
