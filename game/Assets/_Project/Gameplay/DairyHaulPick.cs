using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class DairyHaulPick
    {
        public enum Outcome
        {
            Unknown,
            Incompatible,
            Complete,
            Shortage
        }

        // ExpiryMinute is exclusive: the batch is usable only while pickupMinute < ExpiryMinute.
        // A batch whose expiry equals the pickup minute stays in the warehouse.
        public readonly struct Batch
        {
            public readonly string Id;
            public readonly string ProductId;
            public readonly int Cartons;
            public readonly long ExpiryMinute;

            public Batch(string id, string productId, int cartons, long expiryMinute)
            {
                Id = id;
                ProductId = productId;
                Cartons = cartons;
                ExpiryMinute = expiryMinute;
            }
        }

        public readonly struct Allocation
        {
            public readonly string BatchId;
            public readonly int Cartons;
            public readonly long ExpiryMinute;
            public readonly long RemainingMinutes;

            internal Allocation(string batchId, int cartons, long expiryMinute, long remainingMinutes)
            {
                BatchId = batchId;
                Cartons = cartons;
                ExpiryMinute = expiryMinute;
                RemainingMinutes = remainingMinutes;
            }
        }

        public sealed class Result
        {
            public string ProductId { get; }
            public int RequestedCartons { get; }
            public int PickedCartons { get; }
            public int Shortage { get; }
            public IReadOnlyList<Allocation> Picks { get; }

            internal Result(string productId, int requestedCartons, int pickedCartons, int shortage,
                IReadOnlyList<Allocation> picks)
            {
                ProductId = productId;
                RequestedCartons = requestedCartons;
                PickedCartons = pickedCartons;
                Shortage = shortage;
                Picks = picks;
            }
        }

        // Pallet and refrigeration declaration is checked first. Unknown and Incompatible
        // return the verdict without a pick. Invalid inputs throw; a short warehouse is
        // a Shortage result with the cartons that could still be taken.
        public static (Outcome Status, IReadOnlyList<CargoFit.Feature> Missing, Result Output) Pick(
            CargoFit.Feature? declared,
            string productId,
            int requestedCartons,
            long pickupMinute,
            IReadOnlyList<Batch> batches)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets | CargoFit.Feature.Refrigeration, declared);
            if (fit.Status == CargoFit.Verdict.Unknown)
                return (Outcome.Unknown, fit.Missing, null);
            if (fit.Status == CargoFit.Verdict.Incompatible)
                return (Outcome.Incompatible, fit.Missing, null);

            if (string.IsNullOrWhiteSpace(productId) || productId.Trim() != productId)
                throw new ArgumentException("Product ID must be nonblank and trimmed.", nameof(productId));
            if (requestedCartons < 0)
                throw new ArgumentOutOfRangeException(nameof(requestedCartons), "Requested cartons cannot be negative.");
            if (pickupMinute < 0)
                throw new ArgumentOutOfRangeException(nameof(pickupMinute), "Pickup minute cannot be negative.");
            if (batches == null)
                throw new ArgumentNullException(nameof(batches));

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var eligible = new List<Batch>();
            foreach (var batch in batches)
            {
                if (string.IsNullOrWhiteSpace(batch.Id) || batch.Id.Trim() != batch.Id || !ids.Add(batch.Id))
                    throw new ArgumentException("Batch IDs must be nonblank, trimmed and unique (ordinal).", nameof(batches));
                if (string.IsNullOrWhiteSpace(batch.ProductId) || batch.ProductId.Trim() != batch.ProductId)
                    throw new ArgumentException("Batch product ID must be nonblank and trimmed.", nameof(batches));
                if (batch.Cartons < 0)
                    throw new ArgumentOutOfRangeException(nameof(batches), "Batch cartons cannot be negative.");
                if (batch.ExpiryMinute < 0)
                    throw new ArgumentOutOfRangeException(nameof(batches), "Expiry minute cannot be negative.");

                if (batch.ProductId == productId && batch.Cartons > 0 && batch.ExpiryMinute > pickupMinute)
                    eligible.Add(batch);
            }

            eligible.Sort((left, right) =>
            {
                int byExpiry = left.ExpiryMinute.CompareTo(right.ExpiryMinute);
                return byExpiry != 0 ? byExpiry : string.CompareOrdinal(left.Id, right.Id);
            });

            var picks = new List<Allocation>();
            int remaining = requestedCartons;
            foreach (var batch in eligible)
            {
                if (remaining == 0) break;
                int take = Math.Min(remaining, batch.Cartons);
                picks.Add(new Allocation(batch.Id, take, batch.ExpiryMinute,
                    checked(batch.ExpiryMinute - pickupMinute)));
                remaining -= take;
            }

            int picked = requestedCartons - remaining;
            var result = new Result(productId, requestedCartons, picked, remaining, picks.AsReadOnly());
            return (remaining == 0 ? Outcome.Complete : Outcome.Shortage, fit.Missing, result);
        }
    }
}
