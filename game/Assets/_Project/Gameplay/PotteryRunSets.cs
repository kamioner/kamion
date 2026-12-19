using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class PotteryRunSets
    {
        public readonly struct Line
        {
            public readonly string PatternId;
            public readonly string TypeId;
            public readonly long Count;

            public Line(string patternId, string typeId, long count)
            {
                PatternId = patternId;
                TypeId = typeId;
                Count = count;
            }
        }

        public sealed class Result
        {
            public int Sets { get; }
            public IReadOnlyList<Line> Remaining { get; }
            public IReadOnlyList<Line> Missing { get; }

            internal Result(int sets, List<Line> remaining, List<Line> missing)
            {
                Sets = sets;
                Remaining = remaining.AsReadOnly();
                Missing = missing.AsReadOnly();
            }
        }

        // Each list defines one quantity per pattern/type. An absent stock entry means zero.
        // Invalid data throws. A shortage still yields a plan, possibly with zero complete sets.
        public static (CargoFit.Verdict Status, Result Plan) Calculate(
            CargoFit.Feature? declared, int ordered, IReadOnlyList<Line> stock, IReadOnlyList<Line> recipe)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible) return (fit.Status, null);
            if (ordered <= 0) throw new ArgumentOutOfRangeException(nameof(ordered));

            var available = Index(stock, nameof(stock), 0);
            var perSet = Index(recipe, nameof(recipe), 1);
            if (perSet.Count == 0) throw new ArgumentException("Empty recipe", nameof(recipe));

            int sets = ordered;
            var missing = new List<Line>();
            foreach (var item in perSet)
            {
                available.TryGetValue(item.Key, out long count);
                sets = (int)Math.Min(sets, count / item.Value);
                long demand = checked(item.Value * ordered);
                if (demand > count)
                    missing.Add(new Line(item.Key.Pattern, item.Key.Type, demand - count));
            }

            var remaining = new List<Line>();
            foreach (var item in available)
            {
                perSet.TryGetValue(item.Key, out long required);
                long left = item.Value - checked(required * sets);
                if (left > 0) remaining.Add(new Line(item.Key.Pattern, item.Key.Type, left));
            }

            remaining.Sort(Compare);
            missing.Sort(Compare);
            return (fit.Status, new Result(sets, remaining, missing));
        }

        private static Dictionary<(string Pattern, string Type), long> Index(
            IReadOnlyList<Line> lines, string parameter, int minimum)
        {
            if (lines == null) throw new ArgumentNullException(parameter);
            var index = new Dictionary<(string, string), long>();
            foreach (var line in lines)
            {
                if (string.IsNullOrWhiteSpace(line.PatternId) || string.IsNullOrWhiteSpace(line.TypeId))
                    throw new ArgumentException("Missing ID", parameter);
                if (line.Count < minimum) throw new ArgumentOutOfRangeException(parameter);
                if (!index.TryAdd((line.PatternId, line.TypeId), line.Count))
                    throw new ArgumentException("Duplicate pattern and type", parameter);
            }
            return index;
        }

        private static int Compare(Line a, Line b)
        {
            int pattern = string.CompareOrdinal(a.PatternId, b.PatternId);
            return pattern != 0 ? pattern : string.CompareOrdinal(a.TypeId, b.TypeId);
        }
    }
}
