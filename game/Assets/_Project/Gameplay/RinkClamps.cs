using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class RinkClamps
    {
        public enum Status { Unknown, Incompatible, InvalidData, NoJoint, Shortage, Ready }

        public sealed class Board
        {
            public string Id, StartCap, EndCap;
        }

        public sealed class Run
        {
            public string Id;
            public IReadOnlyList<string> Boards;
            public bool Loop;
        }

        public sealed class Joint
        {
            public string From, To, Part;
            public long Units;
        }

        public sealed class Stock
        {
            public string Part;
            public long Units;
        }

        public readonly struct Line
        {
            public readonly string Part;
            public readonly long Required, Available;
            public long Missing => Math.Max(0L, Required - Available);

            internal Line(string part, long required, long available)
            {
                Part = part;
                Required = required;
                Available = available;
            }
        }

        // Only Ready and Shortage carry a complete bill of materials.
        public static (Status Status, IReadOnlyList<Line> Plan) Check(
            CargoFit.Feature? declared, IReadOnlyList<Run> runs, IReadOnlyList<Board> boards,
            IReadOnlyList<Joint> joints, IReadOnlyList<Stock> stock)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status == CargoFit.Verdict.Unknown) return (Status.Unknown, null);
            if (fit.Status == CargoFit.Verdict.Incompatible) return (Status.Incompatible, null);
            if (runs == null || runs.Count == 0 || boards == null || joints == null || stock == null)
                return (Status.InvalidData, null);

            var types = new Dictionary<string, Board>(StringComparer.Ordinal);
            foreach (var board in boards)
            {
                if (board == null || Blank(board.Id) || Blank(board.StartCap) || Blank(board.EndCap)
                    || !types.TryAdd(board.Id, board))
                    return (Status.InvalidData, null);
            }

            var table = new Dictionary<(string, string), Joint>();
            foreach (var joint in joints)
            {
                if (joint == null || Blank(joint.From) || Blank(joint.To) || Blank(joint.Part)
                    || !types.ContainsKey(joint.From) || !types.ContainsKey(joint.To)
                    || joint.Units <= 0 || !table.TryAdd((joint.From, joint.To), joint))
                    return (Status.InvalidData, null);
            }

            var inventory = new Dictionary<string, long>(StringComparer.Ordinal);
            foreach (var item in stock)
            {
                if (item == null || Blank(item.Part) || item.Units < 0
                    || !inventory.TryAdd(item.Part, item.Units))
                    return (Status.InvalidData, null);
            }

            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var run in runs)
            {
                if (run == null || Blank(run.Id) || !ids.Add(run.Id)
                    || run.Boards == null || run.Boards.Count == 0)
                    return (Status.InvalidData, null);
                foreach (var id in run.Boards)
                    if (Blank(id) || !types.ContainsKey(id)) return (Status.InvalidData, null);
            }

            var totals = new SortedDictionary<string, long>(StringComparer.Ordinal);
            void Add(string part, long units)
            {
                totals.TryGetValue(part, out long previous);
                totals[part] = checked(previous + units);
            }

            try
            {
                foreach (var run in runs)
                {
                    var path = run.Boards;
                    int last = path.Count - 1;
                    if (!run.Loop)
                    {
                        Add(types[path[0]].StartCap, 1);
                        Add(types[path[last]].EndCap, 1);
                    }

                    int edges = run.Loop ? path.Count : last;
                    for (int i = 0; i < edges; i++)
                    {
                        string next = path[i == last ? 0 : i + 1];
                        if (!table.TryGetValue((path[i], next), out var joint))
                            return (Status.NoJoint, null);
                        Add(joint.Part, joint.Units);
                    }
                }
            }
            catch (OverflowException)
            {
                return (Status.InvalidData, null);
            }

            var plan = new List<Line>(totals.Count);
            var status = Status.Ready;
            foreach (var total in totals)
            {
                inventory.TryGetValue(total.Key, out long available);
                var line = new Line(total.Key, total.Value, available);
                if (line.Missing > 0) status = Status.Shortage;
                plan.Add(line);
            }
            return (status, plan.AsReadOnly());
        }

        private static bool Blank(string id) => string.IsNullOrWhiteSpace(id);
    }
}
