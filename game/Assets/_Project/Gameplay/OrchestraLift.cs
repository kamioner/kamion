using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class OrchestraLift
    {
        public readonly struct Case
        {
            public readonly string Id;
            public readonly long Grams;

            public Case(string id, long grams)
            {
                Id = id;
                Grams = grams;
            }
        }

        public enum Outcome { Blocked, InvalidData, Impossible, Planned }

        public sealed class Result
        {
            public CargoFit.Verdict Verdict { get; }
            public Outcome Status { get; }
            public IReadOnlyList<IReadOnlyList<Case>> Groups { get; }
            public long? LastDeliveryMinute { get; }

            internal Result(CargoFit.Verdict verdict, Outcome status,
                List<IReadOnlyList<Case>> groups = null, long? lastDeliveryMinute = null)
            {
                Verdict = verdict;
                Status = status;
                Groups = groups?.AsReadOnly();
                LastDeliveryMinute = lastDeliveryMinute;
            }
        }

        public static Result Plan(CargoFit.Feature? declared, IReadOnlyList<Case> queue,
            int maxCases, long capacityGrams, long crewGrams, long startMinute,
            long deliveryMinutes, long returnMinutes)
        {
            var verdict = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (verdict != CargoFit.Verdict.Compatible)
                return new Result(verdict, Outcome.Blocked);

            if (queue == null || maxCases <= 0 || capacityGrams < 0 || crewGrams < 0 ||
                startMinute < 0 || deliveryMinutes <= 0 || returnMinutes < 0)
                return new Result(verdict, Outcome.InvalidData);

            long payload = capacityGrams - crewGrams;
            var ids = new HashSet<string>(StringComparer.Ordinal);
            bool impossible = false;
            foreach (var item in queue)
            {
                if (string.IsNullOrWhiteSpace(item.Id) || item.Grams <= 0 || !ids.Add(item.Id))
                    return new Result(verdict, Outcome.InvalidData);
                if (item.Grams > payload) impossible = true;
            }
            if (impossible) return new Result(verdict, Outcome.Impossible);

            // Taking the longest feasible prefix leaves a suffix no longer than
            // any other first trip would. Removing cases cannot add trips.
            var groups = new List<IReadOnlyList<Case>>();
            int index = 0;
            while (index < queue.Count)
            {
                var group = new List<Case>();
                long remaining = payload;
                while (index < queue.Count && group.Count < maxCases && queue[index].Grams <= remaining)
                {
                    var item = queue[index++];
                    group.Add(item);
                    remaining -= item.Grams;
                }
                groups.Add(group.AsReadOnly());
            }

            if (groups.Count == 0) return new Result(verdict, Outcome.Planned, groups);
            try
            {
                long last = checked(startMinute + groups.Count * deliveryMinutes +
                    (groups.Count - 1) * returnMinutes);
                return new Result(verdict, Outcome.Planned, groups, last);
            }
            catch (OverflowException)
            {
                return new Result(verdict, Outcome.InvalidData);
            }
        }
    }
}
