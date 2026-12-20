using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Gameplay
{
    public static class DartsBarrelWeight
    {
        public readonly struct Player
        {
            public readonly string Id, Thread;
            public readonly int MinG, MaxG, Demand;

            public Player(string id, string thread, int minG, int maxG, int demand)
            {
                Id = id;
                Thread = thread;
                MinG = minG;
                MaxG = maxG;
                Demand = demand;
            }
        }

        public readonly struct Kit
        {
            public readonly string Id, Thread;
            public readonly int MassG;
            public readonly bool Damaged;

            public Kit(string id, string thread, int massG, bool damaged = false)
            {
                Id = id;
                Thread = thread;
                MassG = massG;
                Damaged = damaged;
            }
        }

        public enum Outcome { Blocked, InvalidData, Infeasible, Covered }

        public sealed class Allocation
        {
            public readonly string PlayerId;
            public readonly IReadOnlyList<string> Assigned, Damaged, WrongThread, OutsideRange;
            public readonly int Missing;

            internal Allocation(Player player, Kit[] kits, HashSet<string> used)
            {
                PlayerId = player.Id;
                var assigned = new List<string>();
                var damaged = new List<string>();
                var wrong = new List<string>();
                var outside = new List<string>();
                foreach (var kit in kits)
                {
                    if (kit.Damaged) damaged.Add(kit.Id);
                    else if (kit.Thread != player.Thread) wrong.Add(kit.Id);
                    else if (kit.MassG < player.MinG || kit.MassG > player.MaxG) outside.Add(kit.Id);
                    else if (assigned.Count < player.Demand && used.Add(kit.Id)) assigned.Add(kit.Id);
                }
                assigned.Sort(StringComparer.Ordinal);
                damaged.Sort(StringComparer.Ordinal);
                wrong.Sort(StringComparer.Ordinal);
                outside.Sort(StringComparer.Ordinal);
                Assigned = assigned.AsReadOnly();
                Damaged = damaged.AsReadOnly();
                WrongThread = wrong.AsReadOnly();
                OutsideRange = outside.AsReadOnly();
                Missing = player.Demand - assigned.Count;
            }
        }

        public static (CargoFit.Verdict Fit, Outcome Status, IReadOnlyList<Allocation> Results)
            Allocate(CargoFit.Feature? declared, IReadOnlyList<Player> players, IReadOnlyList<Kit> kits)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible) return (fit, Outcome.Blocked, null);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            if (players == null || kits == null ||
                players.Any(p => !Valid(p.Id) || !ids.Add(p.Id) || !Valid(p.Thread) ||
                                 p.MinG <= 0 || p.MaxG < p.MinG || p.Demand <= 0))
                return (fit, Outcome.InvalidData, null);

            var used = new HashSet<string>(StringComparer.Ordinal);
            if (kits.Any(k => !Valid(k.Id) || !used.Add(k.Id) || !Valid(k.Thread) || k.MassG <= 0))
                return (fit, Outcome.InvalidData, null);
            used.Clear();

            // Earliest upper bound first. Taking the lightest eligible kit leaves
            // heavier options for later players whose lower bound may be higher.
            var stock = kits.OrderBy(k => k.MassG).ThenBy(k => k.Id, StringComparer.Ordinal).ToArray();
            var results = new List<Allocation>();
            foreach (var player in players.OrderBy(p => p.MaxG).ThenBy(p => p.Id, StringComparer.Ordinal))
                results.Add(new Allocation(player, stock, used));

            results.Sort((a, b) => StringComparer.Ordinal.Compare(a.PlayerId, b.PlayerId));
            var status = results.Any(r => r.Missing > 0) ? Outcome.Infeasible : Outcome.Covered;
            return (fit, status, results.AsReadOnly());
        }

        private static bool Valid(string value) =>
            !string.IsNullOrWhiteSpace(value) && value == value.Trim();
    }
}
