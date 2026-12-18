using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Gameplay
{
    public static class OrchardPressHopper
    {
        public enum Kind { Draw, Drop }
        public enum Status { Unknown, Incompatible, InvalidInput, Completed }

        public readonly struct Event
        {
            public readonly string Id;
            public readonly int Minute;
            public readonly Kind Type;
            public readonly int Kg;

            public Event(string id, int minute, Kind type, int kg)
            {
                Id = id;
                Minute = minute;
                Type = type;
                Kg = kg;
            }
        }

        public readonly struct Step
        {
            public readonly Event Request;
            public readonly int AppliedKg;
            public readonly int StockAfterKg;
            public bool Rejected => Request.Type == Kind.Drop && AppliedKg == 0;
            public int UnmetDrawKg => Request.Type == Kind.Draw ? Request.Kg - AppliedKg : 0;

            internal Step(Event request, int appliedKg, int stockAfterKg)
            {
                Request = request;
                AppliedKg = appliedKg;
                StockAfterKg = stockAfterKg;
            }
        }

        public sealed class Result
        {
            public readonly Status Outcome;
            public readonly IReadOnlyList<Step> Steps;
            public readonly int FinalKg;
            public readonly int FreeKg;
            public readonly long UnmetDrawKg;
            public readonly int RejectedDrops;

            internal Result(Status outcome)
            {
                Outcome = outcome;
                Steps = Array.Empty<Step>();
            }

            internal Result(Step[] steps, int finalKg, int freeKg) : this(Status.Completed)
            {
                Steps = Array.AsReadOnly(steps);
                FinalKg = finalKg;
                FreeKg = freeKg;
                // At most Int32.MaxValue requests of Int32.MaxValue kg each.
                foreach (var step in steps)
                {
                    UnmetDrawKg += step.UnmetDrawKg;
                    if (step.Rejected) RejectedDrops++;
                }
            }
        }

        public static Result Simulate(CargoFit.Feature? declared, int capacityKg, int initialKg,
            IReadOnlyList<Event> events)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return new Result(fit == CargoFit.Verdict.Incompatible ? Status.Incompatible : Status.Unknown);

            if (capacityKg <= 0 || initialKg < 0 || initialKg > capacityKg || events == null)
                return new Result(Status.InvalidInput);

            foreach (var e in events)
                if (string.IsNullOrWhiteSpace(e.Id) || e.Minute < 0 || e.Kg <= 0 ||
                    (e.Type != Kind.Draw && e.Type != Kind.Drop))
                    return new Result(Status.InvalidInput);

            // IDs identify recurring sources. Stable ordering preserves exact ties.
            var ordered = events.OrderBy(e => e.Minute)
                .ThenBy(e => e.Type == Kind.Draw ? 0 : 1)
                .ThenBy(e => e.Id, StringComparer.Ordinal);

            int stock = initialKg;
            var steps = new Step[events.Count];
            int i = 0;
            foreach (var e in ordered)
            {
                int applied;
                if (e.Type == Kind.Draw)
                {
                    applied = Math.Min(stock, e.Kg);
                    stock -= applied;
                }
                else
                {
                    applied = e.Kg <= capacityKg - stock ? e.Kg : 0;
                    stock += applied;
                }
                steps[i++] = new Step(e, applied, stock);
            }
            return new Result(steps, stock, capacityKg - stock);
        }
    }
}
