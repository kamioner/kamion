using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Gameplay
{
    public static class LetterpressRollerKit
    {
        public sealed class Plan
        {
            public IReadOnlyList<(string SocketId, string RollerId)> Assignments { get; }
            public IReadOnlyList<string> Missing { get; }

            internal Plan(List<(string, string)> assignments, List<string> missing)
            {
                Assignments = assignments.AsReadOnly();
                Missing = missing.AsReadOnly();
            }
        }

        // A blocked cargo declaration has no plan. Invalid definitions throw
        // ArgumentException. A valid shortage yields a partial plan.
        public static (CargoFit.Verdict Status, Plan Plan) Match(
            CargoFit.Feature? declared,
            IReadOnlyList<(string Id, string Mount, int MinMm, int MaxMm)> sockets,
            IReadOnlyList<(string Id, string Mount, int LengthMm)> rollers)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (status != CargoFit.Verdict.Compatible) return (status, null);
            if (sockets == null) throw new ArgumentNullException(nameof(sockets));
            if (rollers == null) throw new ArgumentNullException(nameof(rollers));

            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var s in sockets)
                if (string.IsNullOrWhiteSpace(s.Id) || !ids.Add(s.Id) ||
                    string.IsNullOrWhiteSpace(s.Mount) || s.MinMm <= 0 || s.MaxMm < s.MinMm)
                    throw new ArgumentException("Invalid or duplicate socket.", nameof(sockets));
            ids.Clear();
            foreach (var r in rollers)
                if (string.IsNullOrWhiteSpace(r.Id) || !ids.Add(r.Id) ||
                    string.IsNullOrWhiteSpace(r.Mount) || r.LengthMm <= 0)
                    throw new ArgumentException("Invalid or duplicate roller.", nameof(rollers));

            var slots = sockets.OrderBy(s => s.Id, StringComparer.Ordinal).ToArray();
            var stock = rollers.OrderBy(r => r.Id, StringComparer.Ordinal).ToArray();
            var owner = Enumerable.Repeat(-1, stock.Length).ToArray();
            var chosen = Enumerable.Repeat(-1, slots.Length).ToArray();
            var via = new int[stock.Length];
            var queue = new Queue<int>();

            // Shortest augmenting path. Only change existing pairs once a free
            // roller is found, then walk back through the displaced rollers.
            void Augment(int root)
            {
                queue.Clear();
                queue.Enqueue(root);
                Array.Fill(via, -1);
                while (queue.Count > 0)
                {
                    int i = queue.Dequeue();
                    var s = slots[i];
                    for (int j = 0; j < stock.Length; j++)
                    {
                        var r = stock[j];
                        if (via[j] >= 0 || r.Mount != s.Mount ||
                            r.LengthMm < s.MinMm || r.LengthMm > s.MaxMm) continue;
                        via[j] = i;
                        if (owner[j] >= 0)
                        {
                            queue.Enqueue(owner[j]);
                            continue;
                        }

                        while (j >= 0)
                        {
                            int socket = via[j];
                            int previous = chosen[socket];
                            owner[j] = socket;
                            chosen[socket] = j;
                            j = previous;
                        }
                        return;
                    }
                }
            }

            for (int i = 0; i < slots.Length; i++) Augment(i);
            var pairs = new List<(string, string)>();
            var missing = new List<string>();
            for (int i = 0; i < slots.Length; i++)
            {
                if (chosen[i] < 0) missing.Add(slots[i].Id);
                else pairs.Add((slots[i].Id, stock[chosen[i]].Id));
            }
            return (status, new Plan(pairs, missing));
        }
    }
}
