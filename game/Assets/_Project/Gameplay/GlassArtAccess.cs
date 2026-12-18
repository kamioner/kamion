using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class GlassArtAccess
    {
        public readonly struct Crate
        {
            public readonly string Id, StopId;
            public Crate(string id, string stopId) => (Id, StopId) = (id, stopId);
        }

        public readonly struct Row
        {
            public readonly string Id;
            public readonly IReadOnlyList<Crate> FromDoor;
            public Row(string id, params Crate[] fromDoor) => (Id, FromDoor) = (id, fromDoor);
        }

        public readonly struct Block
        {
            public readonly string RowId, BlockingId, BlockedId;
            internal Block(string rowId, string blockingId, string blockedId) =>
                (RowId, BlockingId, BlockedId) = (rowId, blockingId, blockedId);
        }

        public sealed class Result
        {
            public string BlockedStopId { get; }
            public IReadOnlyList<Block> Blocks { get; }
            public bool Accessible => Blocks.Count == 0;

            internal Result(string stopId, List<Block> blocks)
            {
                BlockedStopId = stopId;
                Blocks = blocks.AsReadOnly();
            }
        }

        // Null plan after Compatible means invalid data. Stops define the route,
        // including optional visits without cargo. Empty rows are allowed.
        public static (CargoFit.Verdict Fit, Result Plan) Check(CargoFit.Feature? declared,
            IReadOnlyList<string> stops, IReadOnlyList<Row> rows)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible || stops == null || rows == null)
                return (fit, null);

            var deliveries = new Dictionary<string, List<(int Row, int Depth)>>(StringComparer.Ordinal);
            foreach (string stop in stops)
            {
                if (string.IsNullOrWhiteSpace(stop) || deliveries.ContainsKey(stop))
                    return (fit, null);
                deliveries.Add(stop, new List<(int, int)>());
            }

            var rowIds = new HashSet<string>(StringComparer.Ordinal);
            var crateIds = new HashSet<string>(StringComparer.Ordinal);
            for (int r = 0; r < rows.Count; r++)
            {
                Row row = rows[r];
                if (string.IsNullOrWhiteSpace(row.Id) || !rowIds.Add(row.Id) || row.FromDoor == null)
                    return (fit, null);
                for (int depth = 0; depth < row.FromDoor.Count; depth++)
                {
                    Crate crate = row.FromDoor[depth];
                    if (string.IsNullOrWhiteSpace(crate.Id) || !crateIds.Add(crate.Id) ||
                        crate.StopId == null || !deliveries.TryGetValue(crate.StopId, out var targets))
                        return (fit, null);
                    targets.Add((r, depth));
                }
            }

            var front = new int[rows.Count];
            var blocks = new List<Block>();
            foreach (string stop in stops)
            {
                // Targets within a row are contiguous and ordered from the door.
                int blockedRow = -1;
                foreach (var (r, depth) in deliveries[stop])
                {
                    if (r == blockedRow) continue;
                    if (front[r] == depth)
                    {
                        front[r]++;
                        continue;
                    }

                    Row row = rows[r];
                    blocks.Add(new Block(row.Id, row.FromDoor[front[r]].Id, row.FromDoor[depth].Id));
                    blockedRow = r;
                }
                if (blocks.Count == 0) continue;
                blocks.Sort((a, b) => string.CompareOrdinal(a.RowId, b.RowId));
                return (fit, new Result(stop, blocks));
            }
            return (fit, new Result(null, blocks));
        }
    }
}
