using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class QuarryBeltSwitch
    {
        public readonly struct Order
        {
            public readonly string Id;
            public readonly string Fraction;

            public Order(string id, string fraction)
            {
                Id = id;
                Fraction = fraction;
            }
        }

        public enum Status { Unknown, Incompatible, InvalidInput, Success }

        // Every valid pair admits at least the concatenation of the queues.
        public static (Status Status, IReadOnlyList<string> Ids, int? Changes) Plan(
            CargoFit.Feature? declared, string initial, IReadOnlyList<Order> first, IReadOnlyList<Order> second)
        {
            var fit = CargoFit.Check(CargoFit.Feature.LooseBulk, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (fit.Status == CargoFit.Verdict.Unknown ? Status.Unknown : Status.Incompatible,
                    Array.Empty<string>(), null);

            var invalid = (Status.InvalidInput, Array.Empty<string>(), (int?)null);
            if (first == null || second == null || string.IsNullOrWhiteSpace(initial))
                return invalid;

            int n = first.Count, m = second.Count;
            if (n < 0 || m < 0 || (n + 1L) * (m + 1L) > int.MaxValue)
                return invalid;

            var seen = new HashSet<string>(StringComparer.Ordinal);
            if (!Valid(first, seen) || !Valid(second, seen))
                return invalid;

            // At (i,j), store the remaining cost after taking each possible head,
            // excluding the switch to that head. The terminal suffix costs zero.
            var costs = new (int First, int Second)[n + 1, m + 1];
            (bool TakeFirst, int Cost) Next(int i, int j, string current)
            {
                if (i == n && j == m) return (false, 0);
                var suffix = costs[i, j];
                int a = i == n ? int.MaxValue : checked(suffix.First + (first[i].Fraction == current ? 0 : 1));
                int b = j == m ? int.MaxValue : checked(suffix.Second + (second[j].Fraction == current ? 0 : 1));
                // Unique IDs make the first differing ID decisive for the entire suffix.
                bool takeFirst = a < b || (a == b && string.CompareOrdinal(first[i].Id, second[j].Id) < 0);
                return (takeFirst, takeFirst ? a : b);
            }

            for (int i = n; i >= 0; --i)
            for (int j = m; j >= 0; --j)
            {
                if (i < n) costs[i, j].First = Next(i + 1, j, first[i].Fraction).Cost;
                if (j < m) costs[i, j].Second = Next(i, j + 1, second[j].Fraction).Cost;
            }

            var ids = new string[checked(n + m)];
            int left = 0, right = 0;
            var step = Next(0, 0, initial);
            int changes = step.Cost;
            for (int k = 0; k < ids.Length; ++k)
            {
                Order order = step.TakeFirst ? first[left++] : second[right++];
                ids[k] = order.Id;
                step = Next(left, right, order.Fraction);
            }
            return (Status.Success, Array.AsReadOnly(ids), changes);
        }

        private static bool Valid(IReadOnlyList<Order> queue, HashSet<string> seen)
        {
            foreach (var order in queue)
                if (string.IsNullOrWhiteSpace(order.Id) || string.IsNullOrWhiteSpace(order.Fraction) ||
                    !seen.Add(order.Id)) return false;
            return true;
        }
    }
}
