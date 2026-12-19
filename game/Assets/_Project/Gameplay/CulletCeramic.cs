using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class CulletCeramic
    {
        private const int PartsPerMillion = 1_000_000;

        public readonly struct Sample
        {
            public readonly string DeliveryId;
            public readonly string Id;
            public readonly long MassG;
            public readonly long CeramicG;

            public Sample(string deliveryId, string id, long massG, long ceramicG)
            {
                DeliveryId = deliveryId;
                Id = id;
                MassG = massG;
                CeramicG = ceramicG;
            }
        }

        public enum Decision { NoMeasurement, Accepted, Rejected }

        public readonly struct Result
        {
            public readonly Decision Status;
            public readonly long MassG;
            public readonly long CeramicG;

            internal Result(Decision status, long massG, long ceramicG)
            {
                Status = status;
                MassG = massG;
                CeramicG = ceramicG;
            }
        }

        // Each ID denotes one disjoint portion of the specified delivery.
        public static (CargoFit.Verdict Fit, Result? Measurement) Evaluate(
            CargoFit.Feature? declared, string deliveryId, IReadOnlyList<Sample> samples, int limitPpm)
        {
            var fit = CargoFit.Check(CargoFit.Feature.LooseBulk, declared).Status;
            if (fit != CargoFit.Verdict.Compatible) return (fit, null);

            if (string.IsNullOrWhiteSpace(deliveryId))
                throw new ArgumentException("Missing delivery ID.", nameof(deliveryId));
            if (samples == null) throw new ArgumentNullException(nameof(samples));
            if (limitPpm < 0 || limitPpm > PartsPerMillion)
                throw new ArgumentOutOfRangeException(nameof(limitPpm));

            var ids = new HashSet<string>(StringComparer.Ordinal);
            long mass = 0, ceramic = 0;
            foreach (var sample in samples)
            {
                if (!string.Equals(deliveryId, sample.DeliveryId, StringComparison.Ordinal))
                    throw new ArgumentException("Wrong delivery.", nameof(samples));
                if (string.IsNullOrWhiteSpace(sample.Id) || !ids.Add(sample.Id))
                    throw new ArgumentException("Missing or duplicate sample ID.", nameof(samples));
                if (sample.MassG <= 0 || sample.CeramicG < 0 || sample.CeramicG > sample.MassG)
                    throw new ArgumentOutOfRangeException(nameof(samples));

                checked
                {
                    mass += sample.MassG;
                    ceramic += sample.CeramicG;
                }
            }

            if (mass == 0) return (fit, new Result(Decision.NoMeasurement, 0, 0));

            // Both integer products fit exactly in decimal even at Int64.MaxValue grams.
            bool exceeds = (decimal)ceramic * PartsPerMillion > (decimal)mass * limitPpm;
            return (fit, new Result(exceeds ? Decision.Rejected : Decision.Accepted, mass, ceramic));
        }
    }
}
