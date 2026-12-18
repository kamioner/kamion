using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class ApiaryDrumLoad
    {
        public readonly struct Drum
        {
            public readonly string Id;
            public readonly long TareKg, NetKg;

            public Drum(string id, long tareKg, long netKg)
            {
                Id = id;
                TareKg = tareKg;
                NetKg = netKg;
            }
        }

        public enum Status { Unknown, Incompatible, InvalidData, NoSolution, Loaded }

        public sealed class Result
        {
            public Status State { get; }
            public long NetKg { get; }
            public long GrossKg { get; }
            public IReadOnlyList<string> Ids { get; }

            internal Result(Status state, long net = 0, long gross = 0, string[] ids = null)
            {
                State = state;
                NetKg = net;
                GrossKg = gross;
                Ids = Array.AsReadOnly(ids ?? Array.Empty<string>());
            }
        }

        private sealed class Load
        {
            public readonly Drum Head;
            public readonly Load Tail;
            public readonly long Net;

            public Load(Drum head, Load tail)
            {
                Head = head;
                Tail = tail;
                Net = head.NetKg + (tail?.Net ?? 0);
            }
        }

        public static Result Select(CargoFit.Feature? declared, IReadOnlyList<Drum> drums,
            long maxGrossKg, int slots)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return new Result(fit.Status == CargoFit.Verdict.Incompatible
                    ? Status.Incompatible : Status.Unknown);

            if (drums == null || maxGrossKg < 0 || slots < 0)
                return new Result(Status.InvalidData);

            var seen = new HashSet<string>(StringComparer.Ordinal);
            var candidates = new List<Drum>();
            foreach (var drum in drums)
            {
                if (string.IsNullOrWhiteSpace(drum.Id) || !seen.Add(drum.Id) ||
                    drum.TareKg < 0 || drum.NetKg <= 0 || drum.TareKg > long.MaxValue - drum.NetKg)
                    return new Result(Status.InvalidData);
                if (slots > 0 && drum.TareKg + drum.NetKg <= maxGrossKg)
                    candidates.Add(drum);
            }
            if (candidates.Count == 0) return new Result(Status.NoSolution);

            // Prepending in descending ID order makes every new tie smaller
            // than the old load at the same gross weight and slot count.
            candidates.Sort((a, b) => string.CompareOrdinal(b.Id, a.Id));
            var states = new Dictionary<(long gross, int count), Load> { [(0, 0)] = null };
            foreach (var drum in candidates)
            {
                long gross = drum.TareKg + drum.NetKg;
                // Snapshot prevents reusing this drum. Net is bounded by gross.
                foreach (var entry in new List<KeyValuePair<(long gross, int count), Load>>(states))
                {
                    var key = entry.Key;
                    if (key.count >= slots || key.gross > maxGrossKg - gross) continue;
                    var next = (key.gross + gross, key.count + 1);
                    long net = (entry.Value?.Net ?? 0) + drum.NetKg;
                    if (!states.TryGetValue(next, out var old) || net >= old.Net)
                        states[next] = new Load(drum, entry.Value);
                }
            }

            Load best = null;
            long bestGross = 0;
            foreach (var entry in states)
            {
                var load = entry.Value;
                if (load == null) continue;
                if (best == null || load.Net > best.Net ||
                    (load.Net == best.Net && ComesFirst(load, best)))
                {
                    best = load;
                    bestGross = entry.Key.gross;
                }
            }
            var ids = new List<string>();
            for (var node = best; node != null; node = node.Tail)
                ids.Add(node.Head.Id);
            return new Result(Status.Loaded, best.Net, bestGross, ids.ToArray());
        }

        private static bool ComesFirst(Load a, Load b)
        {
            while (a != null && b != null)
            {
                int order = string.CompareOrdinal(a.Head.Id, b.Head.Id);
                if (order != 0) return order < 0;
                a = a.Tail;
                b = b.Tail;
            }
            return a == null && b != null;
        }
    }
}
