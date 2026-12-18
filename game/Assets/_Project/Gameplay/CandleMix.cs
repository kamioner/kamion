using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Gameplay
{
    public static class CandleMix
    {
        public readonly struct Quantity
        {
            public readonly string Color;
            public readonly int Units;
            public Quantity(string color, int units) => (Color, Units) = (color, units);
        }

        public readonly struct Carton
        {
            public readonly string Id;
            public readonly Quantity[] Contents;
            public Carton(string id, params Quantity[] contents) => (Id, Contents) = (id, contents);
        }

        public readonly struct Balance
        {
            public readonly string Color;
            public readonly int Requested;
            public readonly long Delivered;
            public long Missing => Math.Max(0L, Requested - Delivered);
            public long Surplus => Math.Max(0L, Delivered - Requested);

            internal Balance(Quantity request, long delivered) =>
                (Color, Requested, Delivered) = (request.Color, request.Units, delivered);
        }

        public sealed class Plan
        {
            public IReadOnlyList<string> CartonIds { get; }
            public IReadOnlyList<Balance> Colors { get; }
            public long Missing { get; }
            public long Surplus { get; }
            public bool Complete => Missing == 0;

            internal Plan(string[] ids, Balance[] colors)
            {
                CartonIds = Array.AsReadOnly(ids);
                Colors = Array.AsReadOnly(colors);
                Missing = colors.Sum(c => c.Missing);
                Surplus = colors.Sum(c => c.Surplus);
            }
        }

        // Jeden karton zajmuje jedno miejsce. Popyt definiuje też kolory o zerowym zapotrzebowaniu.
        // Pusty podzbiór jest dopuszczalny. Błędne dane zgłaszamy przez ArgumentException.
        public static (CargoFit.Verdict Status, Plan Result) Solve(
            CargoFit.Feature? declared, int slots, Quantity[] demand, Carton[] cartons)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (status != CargoFit.Verdict.Compatible) return (status, null);
            if (slots < 0) throw new ArgumentOutOfRangeException(nameof(slots));
            if (demand == null) throw new ArgumentNullException(nameof(demand));
            if (cartons == null) throw new ArgumentNullException(nameof(cartons));

            var index = new Dictionary<string, int>(StringComparer.Ordinal);
            for (int i = 0; i < demand.Length; i++)
            {
                var q = demand[i];
                if (string.IsNullOrWhiteSpace(q.Color) || q.Units < 0 || !index.TryAdd(q.Color, i))
                    throw new ArgumentException("Błędna definicja koloru.", nameof(demand));
            }

            var boxes = cartons.OrderBy(b => b.Id, StringComparer.Ordinal).ToArray();
            var seen = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < boxes.Length; i++)
            {
                var box = boxes[i];
                if (string.IsNullOrWhiteSpace(box.Id) || (i > 0 && boxes[i - 1].Id == box.Id)
                    || box.Contents == null || box.Contents.Length == 0)
                    throw new ArgumentException("Błędna definicja kartonu.", nameof(cartons));
                seen.Clear();
                foreach (var q in box.Contents)
                    if (string.IsNullOrWhiteSpace(q.Color) || !index.ContainsKey(q.Color)
                        || !seen.Add(q.Color) || q.Units <= 0)
                        throw new ArgumentException("Błędna zawartość kartonu.", nameof(cartons));
            }

            var delivered = new long[demand.Length];
            long missing = demand.Sum(q => (long)q.Units);
            long surplus = 0;
            var path = new int[Math.Min(slots, boxes.Length)];
            var best = (missing, surplus, count: 0);
            var chosen = Array.Empty<int>();

            void Apply(int box, int sign)
            {
                checked
                {
                    foreach (var q in boxes[box].Contents)
                    {
                        int i = index[q.Color];
                        long before = delivered[i] - demand[i].Units;
                        delivered[i] += sign * (long)q.Units;
                        long after = delivered[i] - demand[i].Units;
                        missing += Math.Max(0L, -after) - Math.Max(0L, -before);
                        surplus += Math.Max(0L, after) - Math.Max(0L, before);
                    }
                }
            }

            // DFS ordinal zachowuje pierwszy remis. Karton, który nie zmniejsza braków,
            // nie pomoże też po dodaniu kolejnych kartonów. Pomijamy całą gałąź.
            int depth = 0, next = 0;
            while (true)
            {
                if (next == boxes.Length || depth == path.Length || missing == 0)
                {
                    if (depth == 0) break;
                    int last = path[--depth];
                    Apply(last, -1);
                    next = last + 1;
                    continue;
                }

                int candidate = next++;
                long previous = missing;
                Apply(candidate, 1);
                if (missing == previous)
                {
                    Apply(candidate, -1);
                    continue;
                }

                path[depth++] = candidate;
                var score = (missing, surplus, depth);
                if (score.CompareTo(best) >= 0) continue;
                best = score;
                chosen = new int[depth];
                Array.Copy(path, chosen, depth);
            }

            foreach (int i in chosen) Apply(i, 1);
            return (status, new Plan(chosen.Select(i => boxes[i].Id).ToArray(),
                demand.Select((q, i) => new Balance(q, delivered[i])).ToArray()));
        }
    }
}
