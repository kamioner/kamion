using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class FossilTourSpine
    {
        public readonly struct Crate
        {
            public readonly string Id;
            public readonly string PartId;

            public Crate(string id, string partId)
            {
                Id = id;
                PartId = partId;
            }
        }

        public enum Outcome { Complete, Missing, Blocked }

        public sealed class Result
        {
            public IReadOnlyList<string> Prefix { get; }
            public string RequiredPartId { get; }
            public string BlockingCrateId { get; }
            public Outcome Status => RequiredPartId == null ? Outcome.Complete :
                BlockingCrateId == null ? Outcome.Missing : Outcome.Blocked;

            internal Result(List<string> prefix, string required = null, string blocker = null)
            {
                Prefix = prefix.AsReadOnly();
                RequiredPartId = required;
                BlockingCrateId = blocker;
            }
        }

        // Each part identifies one specimen. Index zero is the top of a stack.
        // Invalid manifests throw ArgumentException. A valid but impossible order
        // returns the part IDs already unloaded and the first unmet requirement.
        public static (CargoFit.Verdict Verdict, Result Operation) Unpack(
            CargoFit.Feature? declared, string[] order, Crate[][] stacks)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible) return (fit.Status, null);

            if (order == null) throw new ArgumentNullException(nameof(order));
            if (stacks == null) throw new ArgumentNullException(nameof(stacks));

            var required = new HashSet<string>(StringComparer.Ordinal);
            foreach (string part in order)
                if (string.IsNullOrWhiteSpace(part) || !required.Add(part))
                    throw new ArgumentException("Expected unique part IDs.", nameof(order));

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var locations = new Dictionary<string, (int Stack, int Depth)>(StringComparer.Ordinal);
            for (int i = 0; i < stacks.Length; i++)
            {
                var stack = stacks[i] ?? throw new ArgumentException("Null stack.", nameof(stacks));
                for (int j = 0; j < stack.Length; j++)
                {
                    var crate = stack[j];
                    if (string.IsNullOrWhiteSpace(crate.Id) || !ids.Add(crate.Id) ||
                        string.IsNullOrWhiteSpace(crate.PartId) || locations.ContainsKey(crate.PartId))
                        throw new ArgumentException("Expected unique crate and part IDs.", nameof(stacks));
                    locations.Add(crate.PartId, (i, j));
                }
            }

            var top = new int[stacks.Length];
            var prefix = new List<string>();
            foreach (string part in order)
            {
                if (!locations.TryGetValue(part, out var location))
                    return (fit.Status, new Result(prefix, part));

                int i = location.Stack;
                if (top[i] != location.Depth)
                    return (fit.Status, new Result(prefix, part, stacks[i][top[i]].Id));

                // Depth is a valid array index, so advancing to Length is safe.
                top[i]++;
                prefix.Add(part);
            }
            return (fit.Status, new Result(prefix));
        }
    }
}
