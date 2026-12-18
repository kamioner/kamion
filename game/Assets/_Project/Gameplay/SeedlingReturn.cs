using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace Game.Gameplay
{
    public static class SeedlingReturn
    {
        public enum Action { Issue, Transfer, Return }
        public enum Outcome { Success, InvalidData, Infeasible }

        // A missing endpoint denotes the nursery. Only Issue sets an absolute deadline.
        public readonly struct Movement
        {
            public readonly string RackId;
            public readonly Action Kind;
            public readonly long Minute;
            public readonly string From, To;
            public readonly long? DueMinute;

            public Movement(string rackId, Action kind, long minute, string from, string to,
                long? dueMinute = null)
            {
                RackId = rackId;
                Kind = kind;
                Minute = minute;
                From = from;
                To = to;
                DueMinute = dueMinute;
            }
        }

        public sealed class Result
        {
            public Outcome Status { get; }
            public int? FailedIndex { get; }
            // Null holder = at nursery. Invalid data has no snapshot.
            public IReadOnlyDictionary<string, string> Holders { get; }
            public IReadOnlyList<string> Overdue { get; }

            internal Result(Outcome status, int? failedIndex = null,
                IDictionary<string, string> holders = null, List<string> overdue = null)
            {
                Status = status;
                FailedIndex = failedIndex;
                if (holders != null)
                    Holders = new ReadOnlyDictionary<string, string>(holders);
                Overdue = overdue?.AsReadOnly();
            }
        }

        // Replay the chronological prefix through minute, including ties in input order.
        public static (CargoFit.Verdict Verdict, Result Operation) Check(
            CargoFit.Feature? declared, IReadOnlyList<string> rackIds,
            IReadOnlyList<Movement> events, long minute)
        {
            var verdict = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (verdict != CargoFit.Verdict.Compatible)
                return (verdict, null);

            if (rackIds == null || events == null || minute < 0)
                return (verdict, new Result(Outcome.InvalidData));

            var holders = new SortedDictionary<string, string>(StringComparer.Ordinal);
            foreach (string id in rackIds)
            {
                if (string.IsNullOrWhiteSpace(id) || holders.ContainsKey(id))
                    return (verdict, new Result(Outcome.InvalidData));
                holders.Add(id, null);
            }

            var deadlines = new Dictionary<string, long>(StringComparer.Ordinal);
            long previous = 0;
            int? failed = null;
            for (int i = 0; i < events.Count; i++)
            {
                Movement e = events[i];
                if (e.Minute < previous || !Valid(e) || !holders.TryGetValue(e.RackId, out string holder))
                    return (verdict, new Result(Outcome.InvalidData, i));
                previous = e.Minute;
                if (e.Minute > minute)
                    continue;

                if (holder != e.From)
                {
                    failed = i;
                    break;
                }

                holders[e.RackId] = e.To;
                if (e.Kind == Action.Issue)
                    deadlines.Add(e.RackId, e.DueMinute.Value);
                else if (e.Kind == Action.Return)
                    deadlines.Remove(e.RackId);
            }

            // Compare absolute minutes directly, even at long.MaxValue.
            var overdue = new List<string>();
            foreach (string id in holders.Keys)
                if (deadlines.TryGetValue(id, out long due) && due < minute)
                    overdue.Add(id);

            var status = failed.HasValue ? Outcome.Infeasible : Outcome.Success;
            return (verdict, new Result(status, failed, holders, overdue));
        }

        private static bool Valid(Movement e)
        {
            if (string.IsNullOrWhiteSpace(e.RackId))
                return false;

            switch (e.Kind)
            {
                case Action.Issue:
                    return e.From == null && !string.IsNullOrWhiteSpace(e.To)
                        && e.DueMinute >= e.Minute;
                case Action.Transfer:
                    return !string.IsNullOrWhiteSpace(e.From) && !string.IsNullOrWhiteSpace(e.To)
                        && e.From != e.To && !e.DueMinute.HasValue;
                case Action.Return:
                    return !string.IsNullOrWhiteSpace(e.From) && e.To == null && !e.DueMinute.HasValue;
                default:
                    return false;
            }
        }
    }
}
