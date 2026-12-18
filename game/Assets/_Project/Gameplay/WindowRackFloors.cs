using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class WindowRackFloors
    {
        public enum Outcome { NotEvaluated, InvalidData, Infeasible, Planned }

        public readonly struct Window
        {
            public readonly string Id;
            public readonly int Floor;
            public readonly long Grams;

            public Window(string id, int floor, long grams)
            {
                Id = id;
                Floor = floor;
                Grams = grams;
            }
        }

        public readonly struct FloorTime
        {
            public readonly int Floor;
            public readonly long CycleMinutes;

            public FloorTime(int floor, long cycleMinutes)
            {
                Floor = floor;
                CycleMinutes = cycleMinutes;
            }
        }

        public readonly struct Result
        {
            public readonly CargoFit.Verdict Fit;
            public readonly Outcome Status;
            public readonly (int Cycles, long Minutes)? Plan;

            internal Result(CargoFit.Verdict fit, Outcome status, (int, long)? plan = null)
            {
                Fit = fit;
                Status = status;
                Plan = plan;
            }
        }

        // Floor zero is ground level. Each started cycle incurs its full duration.
        public static Result Evaluate(CargoFit.Feature? declared, IReadOnlyList<Window> queue,
            IReadOnlyList<FloorTime> times, int maxPieces, long maxGrams)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return new Result(fit, Outcome.NotEvaluated);

            var invalid = new Result(fit, Outcome.InvalidData);
            if (queue == null || times == null || maxPieces <= 0 || maxGrams <= 0)
                return invalid;

            var minutes = new Dictionary<int, long>();
            foreach (var time in times)
            {
                if (time.Floor < 0 || time.CycleMinutes <= 0 ||
                    !minutes.TryAdd(time.Floor, time.CycleMinutes))
                    return invalid;
            }

            var ids = new HashSet<string>(StringComparer.Ordinal);
            bool overweight = false;
            foreach (var window in queue)
            {
                if (string.IsNullOrWhiteSpace(window.Id) || !ids.Add(window.Id) ||
                    window.Grams <= 0 || !minutes.ContainsKey(window.Floor))
                    return invalid;
                overweight |= window.Grams > maxGrams;
            }
            if (overweight)
                return new Result(fit, Outcome.Infeasible);

            // Taking the longest feasible prefix can only shorten subsequent blocks.
            // Positive weights and fixed order make this optimal for each floor run.
            int cycles = 0, pieces = 0, floor = -1;
            long totalMinutes = 0, grams = 0;
            foreach (var window in queue)
            {
                if (window.Floor != floor || pieces == maxPieces || window.Grams > maxGrams - grams)
                {
                    floor = window.Floor;
                    long duration = minutes[floor];
                    if (duration > long.MaxValue - totalMinutes)
                        return invalid;
                    totalMinutes += duration;
                    cycles++;
                    pieces = 0;
                    grams = 0;
                }
                pieces++;
                grams += window.Grams;
            }
            return new Result(fit, Outcome.Planned, (cycles, totalMinutes));
        }
    }
}
