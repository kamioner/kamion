using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class DockTransferShift
    {
        public readonly struct Operation
        {
            public readonly string Id, CrewId;
            public readonly long Start, End, Workers;

            public Operation(string id, string crewId, long start, long end, long workers)
            {
                Id = id;
                CrewId = crewId;
                Start = start;
                End = end;
                Workers = workers;
            }
        }

        public enum Status { Unknown, Incompatible, Ready, InvalidInput, Overflow }

        public sealed class Crew
        {
            public string Id { get; }
            public long RemainingWorkerMinutes { get; }
            public IReadOnlyList<string> ActiveIds { get; }

            internal Crew(string id, long minutes, List<string> ids)
            {
                Id = id;
                RemainingWorkerMinutes = minutes;
                ActiveIds = ids.AsReadOnly();
            }
        }

        public sealed class Result
        {
            public Status State { get; }
            public IReadOnlyList<string> Completed { get; }
            public IReadOnlyList<string> Active { get; }
            public IReadOnlyList<string> Pending { get; }
            public IReadOnlyList<Crew> Crews { get; }

            internal Result(Status state, List<string> completed = null, List<string> active = null,
                List<string> pending = null, List<Crew> crews = null)
            {
                State = state;
                Completed = (completed ?? new List<string>()).AsReadOnly();
                Active = (active ?? new List<string>()).AsReadOnly();
                Pending = (pending ?? new List<string>()).AsReadOnly();
                Crews = (crews ?? new List<Crew>()).AsReadOnly();
            }
        }

        // Snapshot at boundary, in simulation minutes since the epoch. Intervals are [Start, End).
        public static Result Evaluate(CargoFit.Feature? declared, long boundary, IReadOnlyList<Operation> operations)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status == CargoFit.Verdict.Unknown) return new Result(Status.Unknown);
            if (fit.Status != CargoFit.Verdict.Compatible) return new Result(Status.Incompatible);
            if (boundary < 0 || operations == null) return new Result(Status.InvalidInput);

            var ordered = new SortedDictionary<string, Operation>(StringComparer.Ordinal);
            foreach (var op in operations)
            {
                if (string.IsNullOrWhiteSpace(op.Id) || string.IsNullOrWhiteSpace(op.CrewId) ||
                    op.Start < 0 || op.End <= op.Start || op.Workers <= 0 || ordered.ContainsKey(op.Id))
                    return new Result(Status.InvalidInput);
                ordered.Add(op.Id, op);
            }

            var completed = new List<string>();
            var active = new List<string>();
            var pending = new List<string>();
            var groups = new SortedDictionary<string, (long Minutes, List<string> Ids)>(StringComparer.Ordinal);
            foreach (var op in ordered.Values)
            {
                if (!groups.TryGetValue(op.CrewId, out var crew))
                    crew = (0, new List<string>());

                if (op.End <= boundary) completed.Add(op.Id);
                else if (op.Start > boundary) pending.Add(op.Id);
                else
                {
                    try
                    {
                        crew.Minutes = checked(crew.Minutes + (op.End - boundary) * op.Workers);
                    }
                    catch (OverflowException)
                    {
                        return new Result(Status.Overflow);
                    }
                    active.Add(op.Id);
                    crew.Ids.Add(op.Id);
                }
                groups[op.CrewId] = crew;
            }

            var crews = new List<Crew>();
            foreach (var group in groups)
                crews.Add(new Crew(group.Key, group.Value.Minutes, group.Value.Ids));
            return new Result(Status.Ready, completed, active, pending, crews);
        }
    }
}
