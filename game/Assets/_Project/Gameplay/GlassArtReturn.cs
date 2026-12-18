using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class GlassArtReturn
    {
        public enum Action { Issue, Return }
        public enum Fault { AlreadyIssued, AtBase, WrongPoint }

        public readonly struct Movement
        {
            public readonly string RackId, PointId;
            public readonly Action Kind;
            public readonly long Minute;
            public readonly long? DueMinute;

            public Movement(string rackId, string pointId, Action kind, long minute, long? dueMinute = null)
            {
                RackId = rackId;
                PointId = pointId;
                Kind = kind;
                Minute = minute;
                DueMinute = dueMinute;
            }
        }

        public sealed class Report
        {
            public readonly IReadOnlyDictionary<string, string> Holders;
            public readonly IReadOnlyList<string> Overdue;
            public readonly IReadOnlyList<(int Index, Fault Reason)> Rejected;

            internal Report(SortedDictionary<string, string> holders, List<string> overdue,
                List<(int, Fault)> rejected)
            {
                Holders = holders;
                Overdue = overdue.AsReadOnly();
                Rejected = rejected.AsReadOnly();
            }
        }

        // Compatible + null report means malformed data. Rejected moves retain their input index.
        // Points are destinations, distinct from bases. Equal minutes preserve journal order.
        public static (CargoFit.Verdict Status, Report Result) Check(CargoFit.Feature? declared,
            IReadOnlyList<(string Id, string BaseId)> racks, IReadOnlyList<string> points,
            IReadOnlyList<Movement> journal, long inspectionMinute)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (status != CargoFit.Verdict.Compatible || racks == null || points == null ||
                journal == null || inspectionMinute < 0)
                return (status, null);

            var destinations = new HashSet<string>(StringComparer.Ordinal);
            foreach (var point in points)
                if (string.IsNullOrWhiteSpace(point) || !destinations.Add(point))
                    return (status, null);

            var bases = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (var rack in racks)
            {
                if (string.IsNullOrWhiteSpace(rack.Id) || string.IsNullOrWhiteSpace(rack.BaseId) ||
                    destinations.Contains(rack.BaseId) || bases.ContainsKey(rack.Id))
                    return (status, null);
                bases.Add(rack.Id, rack.BaseId);
            }

            var holders = new SortedDictionary<string, string>(bases, StringComparer.Ordinal);
            var deadlines = new Dictionary<string, long>(StringComparer.Ordinal);
            var rejected = new List<(int, Fault)>();
            long previous = 0;
            for (int i = 0; i < journal.Count; i++)
            {
                var move = journal[i];
                if (move.Minute > inspectionMinute) continue;
                string id = move.RackId;
                if (move.Minute < previous || id == null || !bases.TryGetValue(id, out var home) ||
                    !destinations.Contains(move.PointId))
                    return (status, null);
                previous = move.Minute;

                switch (move.Kind)
                {
                    case Action.Issue:
                        if (!move.DueMinute.HasValue || move.DueMinute.Value < move.Minute)
                            return (status, null);
                        if (deadlines.ContainsKey(id))
                        {
                            rejected.Add((i, Fault.AlreadyIssued));
                            break;
                        }
                        holders[id] = move.PointId;
                        deadlines.Add(id, move.DueMinute.Value);
                        break;
                    case Action.Return:
                        if (move.DueMinute.HasValue) return (status, null);
                        if (!deadlines.ContainsKey(id))
                            rejected.Add((i, Fault.AtBase));
                        else if (holders[id] != move.PointId)
                            rejected.Add((i, Fault.WrongPoint));
                        else
                        {
                            holders[id] = home;
                            deadlines.Remove(id);
                        }
                        break;
                    default:
                        return (status, null);
                }
            }

            var overdue = new List<string>();
            foreach (string id in holders.Keys)
                if (deadlines.TryGetValue(id, out long due) && inspectionMinute > due)
                    overdue.Add(id);
            return (status, new Report(holders, overdue, rejected));
        }
    }
}
