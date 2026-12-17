using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class PickupPairs
    {
        public enum Verdict { Unknown, Incompatible, Invalid, Overflow, Clear, Conflict }

        public readonly struct Batch
        {
            public readonly string Id;
            public readonly string Group;

            public Batch(string id, string group)
            {
                Id = id;
                Group = group;
            }
        }

        // Canonical order for both forbidden groups and conflicting batch IDs.
        public readonly struct Pair
        {
            public readonly string First;
            public readonly string Second;

            public Pair(string a, string b)
            {
                if (string.CompareOrdinal(a, b) > 0) (a, b) = (b, a);
                First = a;
                Second = b;
            }
        }

        public static (Verdict Status, IReadOnlyList<Pair> Conflicts) Check(
            CargoFit.Feature? declared, IReadOnlyList<Batch> onboard,
            IReadOnlyList<Batch> pickups, IReadOnlyList<Pair> forbidden)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status == CargoFit.Verdict.Incompatible)
                return (Verdict.Incompatible, Array.Empty<Pair>());
            if (fit.Status != CargoFit.Verdict.Compatible ||
                onboard == null || pickups == null || forbidden == null)
                return (Verdict.Unknown, Array.Empty<Pair>());

            var rules = new HashSet<Pair>();
            foreach (var pair in forbidden)
            {
                if (string.IsNullOrWhiteSpace(pair.First) || string.IsNullOrWhiteSpace(pair.Second))
                    return (Verdict.Invalid, Array.Empty<Pair>());
                rules.Add(pair);
            }

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var loaded = new Dictionary<string, List<string>>(StringComparer.Ordinal);
            var incoming = new Dictionary<string, List<string>>(StringComparer.Ordinal);
            if (!Index(onboard, loaded) || !Index(pickups, incoming))
                return (Verdict.Invalid, Array.Empty<Pair>());

            // Count before allocating. A same-group rule covers unordered pairs only.
            long count = 0;
            foreach (var rule in rules)
            {
                long a = Size(incoming, rule.First);
                long b = Size(incoming, rule.Second);
                count += a * Size(loaded, rule.Second);
                if (rule.First == rule.Second)
                    count += a * (a - 1) / 2;
                else
                    count += b * Size(loaded, rule.First) + a * b;
                if (count > int.MaxValue)
                    return (Verdict.Overflow, Array.Empty<Pair>());
            }

            var conflicts = new List<Pair>((int)count);
            foreach (var rule in rules)
            {
                incoming.TryGetValue(rule.First, out var a);
                incoming.TryGetValue(rule.Second, out var b);
                loaded.TryGetValue(rule.First, out var x);
                loaded.TryGetValue(rule.Second, out var y);
                AddPairs(a, y);
                if (rule.First != rule.Second) AddPairs(b, x);
                AddPairs(a, b);
            }

            conflicts.Sort((left, right) =>
            {
                int first = string.CompareOrdinal(left.First, right.First);
                return first != 0 ? first : string.CompareOrdinal(left.Second, right.Second);
            });
            return (count == 0 ? Verdict.Clear : Verdict.Conflict, conflicts.AsReadOnly());

            bool Index(IReadOnlyList<Batch> batches, Dictionary<string, List<string>> groups)
            {
                foreach (var batch in batches)
                {
                    if (string.IsNullOrWhiteSpace(batch.Id) || string.IsNullOrWhiteSpace(batch.Group)
                        || !ids.Add(batch.Id)) return false;
                    if (!groups.TryGetValue(batch.Group, out var group))
                        groups.Add(batch.Group, group = new List<string>());
                    group.Add(batch.Id);
                }
                return true;
            }

            void AddPairs(List<string> left, List<string> right)
            {
                if (left == null || right == null) return;
                for (int i = 0; i < left.Count; i++)
                    for (int j = left == right ? i + 1 : 0; j < right.Count; j++)
                        conflicts.Add(new Pair(left[i], right[j]));
            }
        }

        private static int Size(Dictionary<string, List<string>> groups, string key) =>
            groups.TryGetValue(key, out var group) ? group.Count : 0;
    }
}
