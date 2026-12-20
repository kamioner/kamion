using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class HandballCartLift
    {
        public readonly struct Cart
        {
            public readonly string Id;
            public readonly long MassG;

            public Cart(string id, long massG)
            {
                Id = id;
                MassG = massG;
            }
        }

        public enum Outcome { Skipped, InvalidData, Infeasible, Planned }

        public sealed class Batch
        {
            // Cart IDs in queue order.
            public readonly IReadOnlyList<string> CartIds;
            public readonly long TotalMassG;

            internal Batch(List<string> cartIds, long totalMassG)
            {
                CartIds = cartIds.AsReadOnly();
                TotalMassG = totalMassG;
            }
        }

        public sealed class Result
        {
            public CargoFit.Verdict Fit { get; }
            public Outcome Status { get; }
            // Maximal consecutive batches in queue order; up to the first blocked cart when Infeasible.
            public IReadOnlyList<Batch> Batches { get; }
            // Queue index of the first cart that cannot ride even in an empty lift; -1 when none.
            public int FirstBlockedIndex { get; }
            public string FirstBlockedId { get; }

            internal Result(CargoFit.Verdict fit, Outcome status,
                List<Batch> batches = null, int firstBlockedIndex = -1, string firstBlockedId = null)
            {
                Fit = fit;
                Status = status;
                Batches = batches != null
                    ? (IReadOnlyList<Batch>)batches.AsReadOnly()
                    : (IReadOnlyList<Batch>)Array.Empty<Batch>();
                FirstBlockedIndex = firstBlockedIndex;
                FirstBlockedId = firstBlockedId;
            }
        }

        // A blocked fit has no plan. For compatible cargo the queue is split greedily into
        // maximal consecutive batches by mass (g) and places; a cart heavier than the empty
        // lift limit makes the queue infeasible at its position. The input is never modified.
        public static Result Plan(CargoFit.Feature? declared, IReadOnlyList<Cart> queue,
            int places, long capacityG)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return new Result(fit, Outcome.Skipped);

            if (places <= 0 || capacityG <= 0 || queue == null)
                return new Result(fit, Outcome.InvalidData);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < queue.Count; i++)
            {
                var cart = queue[i];
                if (string.IsNullOrWhiteSpace(cart.Id) || cart.Id != cart.Id.Trim() || !ids.Add(cart.Id) ||
                    cart.MassG <= 0)
                    return new Result(fit, Outcome.InvalidData);
            }

            try
            {
                var batches = new List<Batch>();
                var current = new List<string>();
                long currentMassG = 0;
                for (int i = 0; i < queue.Count; i++)
                {
                    var cart = queue[i];
                    if (cart.MassG > capacityG)
                    {
                        if (current.Count > 0)
                            batches.Add(new Batch(current, currentMassG));
                        return new Result(fit, Outcome.Infeasible, batches, i, cart.Id);
                    }

                    if (current.Count == places ||
                        checked(currentMassG + cart.MassG) > capacityG)
                    {
                        if (current.Count > 0)
                            batches.Add(new Batch(current, currentMassG));
                        current = new List<string>();
                        currentMassG = 0;
                    }

                    current.Add(cart.Id);
                    currentMassG = checked(currentMassG + cart.MassG);
                }
                if (current.Count > 0)
                    batches.Add(new Batch(current, currentMassG));
                return new Result(fit, Outcome.Planned, batches);
            }
            catch (OverflowException)
            {
                return new Result(fit, Outcome.InvalidData);
            }
        }
    }
}
