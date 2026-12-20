using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class PetanqueBouleSpecMatch
    {
        public readonly struct Court
        {
            public readonly string Id;
            public readonly int Demand, MinMm, MaxMm, MinG, MaxG;

            public Court(string id, int demand, int minMm, int maxMm, int minG, int maxG)
            {
                Id = id;
                Demand = demand;
                MinMm = minMm;
                MaxMm = maxMm;
                MinG = minG;
                MaxG = maxG;
            }
        }

        public readonly struct Boule
        {
            public readonly string Id;
            public readonly int DiameterMm, MassG;
            public readonly bool Damaged;

            public Boule(string id, int diameterMm, int massG, bool damaged = false)
            {
                Id = id;
                DiameterMm = diameterMm;
                MassG = massG;
                Damaged = damaged;
            }
        }

        [Flags]
        public enum Reason { None = 0, Damaged = 1, Diameter = 2, Mass = 4 }
        public enum Outcome { InvalidData, Infeasible, Covered }

        public sealed class CourtResult
        {
            public string Id { get; }
            public int Missing { get; }
            public IReadOnlyList<string> Assigned { get; }
            public IReadOnlyList<(string Id, Reason Reasons)> Rejected { get; }

            internal CourtResult(Court court, List<string> assigned, List<(string, Reason)> rejected)
            {
                Id = court.Id;
                Missing = court.Demand - assigned.Count;
                Assigned = assigned.AsReadOnly();
                Rejected = rejected.AsReadOnly();
            }
        }

        public static (CargoFit.Verdict Verdict, Outcome? Status, IReadOnlyList<CourtResult> Courts)
            Match(CargoFit.Feature? declared, IReadOnlyList<Court> courts, IReadOnlyList<Boule> boules)
        {
            var verdict = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (verdict != CargoFit.Verdict.Compatible) return (verdict, null, null);
            if (courts == null || boules == null) return (verdict, Outcome.InvalidData, null);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var fields = new List<Court>();
            foreach (var c in courts)
            {
                if (string.IsNullOrWhiteSpace(c.Id) || !ids.Add(c.Id) || c.Demand < 0 ||
                    c.MinMm <= 0 || c.MinMm > c.MaxMm || c.MinG <= 0 || c.MinG > c.MaxG)
                    return (verdict, Outcome.InvalidData, null);
                fields.Add(c);
            }

            ids.Clear();
            var stock = new List<Boule>();
            foreach (var b in boules)
            {
                if (string.IsNullOrWhiteSpace(b.Id) || !ids.Add(b.Id) || b.DiameterMm <= 0 || b.MassG <= 0)
                    return (verdict, Outcome.InvalidData, null);
                stock.Add(b);
            }

            fields.Sort((x, y) => string.CompareOrdinal(x.Id, y.Id));
            stock.Sort((x, y) => string.CompareOrdinal(x.Id, y.Id));
            var owner = new int[stock.Count];
            Array.Fill(owner, -1);
            // No demand sum or allocation proportional to requested quantities.
            int available = stock.Count;
            for (int i = 0; i < fields.Count && available > 0; i++)
            {
                for (int left = fields[i].Demand; left > 0 && available > 0; left--)
                {
                    if (!AssignOne(i, fields, stock, owner)) break;
                    available--;
                }
            }

            var results = new List<CourtResult>();
            var status = Outcome.Covered;
            for (int i = 0; i < fields.Count; i++)
            {
                var assigned = new List<string>();
                var rejected = new List<(string, Reason)>();
                for (int j = 0; j < stock.Count; j++)
                {
                    if (owner[j] == i) assigned.Add(stock[j].Id);
                    var reason = Reject(fields[i], stock[j]);
                    if (reason != Reason.None) rejected.Add((stock[j].Id, reason));
                }
                var result = new CourtResult(fields[i], assigned, rejected);
                if (result.Missing > 0) status = Outcome.Infeasible;
                results.Add(result);
            }
            return (verdict, status, results.AsReadOnly());
        }

        private static Reason Reject(Court c, Boule b)
        {
            var reason = b.Damaged ? Reason.Damaged : Reason.None;
            if (b.DiameterMm < c.MinMm || b.DiameterMm > c.MaxMm) reason |= Reason.Diameter;
            if (b.MassG < c.MinG || b.MassG > c.MaxG) reason |= Reason.Mass;
            return reason;
        }

        // Find an augmenting path. Reassign only after reaching a free boule,
        // so each earlier court keeps its count even if the search fails.
        private static bool AssignOne(int start, List<Court> fields, List<Boule> stock, int[] owner)
        {
            var queue = new Queue<int>();
            var path = new Dictionary<int, (int Parent, int Boule)>();
            queue.Enqueue(start);
            while (queue.Count > 0)
            {
                int current = queue.Dequeue();
                for (int j = 0; j < stock.Count; j++)
                {
                    if (Reject(fields[current], stock[j]) != Reason.None) continue;
                    int next = owner[j];
                    if (next < 0)
                    {
                        owner[j] = current;
                        while (current != start)
                        {
                            var step = path[current];
                            owner[step.Boule] = step.Parent;
                            current = step.Parent;
                        }
                        return true;
                    }
                    if (next == start || path.ContainsKey(next)) continue;
                    path.Add(next, (current, j));
                    queue.Enqueue(next);
                }
            }
            return false;
        }
    }
}
