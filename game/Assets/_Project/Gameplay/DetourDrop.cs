using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class DetourDrop
    {
        public sealed class Access
        {
            public IReadOnlyList<string> AccessiblePrefix { get; }
            public string FirstBlocker { get; }
            public IReadOnlyList<string> RemainingIds { get; }

            internal Access(List<string> prefix, string blocker, List<string> remaining)
            {
                AccessiblePrefix = prefix.AsReadOnly();
                FirstBlocker = blocker;
                RemainingIds = remaining.AsReadOnly();
            }
        }

        // A missing result means the vehicle did not pass CargoFit. Invalid manifests
        // throw ArgumentException. A physical obstruction is a valid partial result.
        public static (CargoFit.Verdict Status, Access Result) Check(
            CargoFit.Feature? declared, IReadOnlyList<string> fromDoors,
            IEnumerable<string> orderedIds)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (status != CargoFit.Verdict.Compatible) return (status, null);

            var aboard = UniqueIds(fromDoors, nameof(fromDoors));
            var pending = UniqueIds(orderedIds, nameof(orderedIds));
            if (!pending.IsSubsetOf(aboard))
                throw new ArgumentException("Ordered stand is absent from the vehicle.", nameof(orderedIds));

            var prefix = new List<string>();
            string blocker = null;
            foreach (string id in fromDoors)
            {
                if (pending.Count == 0) break;
                if (!pending.Remove(id))
                {
                    blocker = id;
                    break;
                }
                prefix.Add(id);
            }

            var remaining = new List<string>(pending);
            remaining.Sort(StringComparer.Ordinal);
            return (status, new Access(prefix, blocker, remaining));
        }

        private static HashSet<string> UniqueIds(IEnumerable<string> ids, string parameter)
        {
            if (ids == null) throw new ArgumentNullException(parameter);
            var unique = new HashSet<string>(StringComparer.Ordinal);
            foreach (string id in ids)
                if (string.IsNullOrWhiteSpace(id) || id != id.Trim() || !unique.Add(id))
                    throw new ArgumentException("Invalid or duplicate stand ID.", parameter);
            return unique;
        }
    }
}
