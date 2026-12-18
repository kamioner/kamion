using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class HoneyTare
    {
        public readonly struct Bucket
        {
            public readonly string Id;
            public readonly long TareGrams;

            public Bucket(string id, long tareGrams)
            {
                Id = id;
                TareGrams = tareGrams;
            }
        }

        public enum Status { Unknown, Incompatible, InvalidData, Accepted, Rejected }

        public readonly struct Result
        {
            public readonly Status State;
            public readonly long? NetGrams;
            // Measured net minus declared net.
            public readonly long? DifferenceGrams;
            public bool Accepted => State == Status.Accepted;

            internal Result(Status state, long? net = null, long? difference = null)
            {
                State = state;
                NetGrams = net;
                DifferenceGrams = difference;
            }
        }

        public static Result Check(CargoFit.Feature? declared, long grossGrams,
            long carrierTareGrams, IReadOnlyList<Bucket> buckets,
            long declaredNetGrams, long toleranceGrams)
        {
            switch (CargoFit.Check(CargoFit.Feature.Pallets, declared).Status)
            {
                case CargoFit.Verdict.Compatible: break;
                case CargoFit.Verdict.Incompatible: return new Result(Status.Incompatible);
                default: return new Result(Status.Unknown);
            }

            if (carrierTareGrams < 0 || grossGrams < carrierTareGrams ||
                declaredNetGrams < 0 || toleranceGrams < 0 || buckets == null)
                return new Result(Status.InvalidData);

            // Subtract only bounded amounts so even an overflowing total tare is rejected.
            long net = grossGrams - carrierTareGrams;
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (Bucket bucket in buckets)
            {
                if (string.IsNullOrWhiteSpace(bucket.Id) || !ids.Add(bucket.Id) ||
                    bucket.TareGrams < 0 || bucket.TareGrams > net)
                    return new Result(Status.InvalidData);
                net -= bucket.TareGrams;
            }

            long difference = net - declaredNetGrams;
            bool accepted = Math.Abs(difference) <= toleranceGrams;
            return new Result(accepted ? Status.Accepted : Status.Rejected, net, difference);
        }
    }
}
