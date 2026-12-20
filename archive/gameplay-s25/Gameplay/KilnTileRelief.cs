using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class KilnTileRelief
    {
        public readonly struct Tile
        {
            public readonly string Id;
            public readonly int HeightMm, ClearanceMm;

            public Tile(string id, int heightMm, int clearanceMm)
            {
                Id = id;
                HeightMm = heightMm;
                ClearanceMm = clearanceMm;
            }
        }

        public readonly struct Chamber
        {
            public readonly string Id;
            public readonly int HeightMm;
            public readonly bool IsFree;

            public Chamber(string id, int heightMm, bool isFree)
            {
                Id = id;
                HeightMm = heightMm;
                IsFree = isFree;
            }
        }

        public enum Outcome { InvalidData, NoSpace, Assigned }

        public sealed class Result
        {
            public Outcome Status { get; }
            public IReadOnlyList<(string TileId, string ChamberId)> Assignments { get; }

            internal Result(Outcome status, (string, string)[] pairs = null)
            {
                Status = status;
                Assignments = Array.AsReadOnly(pairs ?? Array.Empty<(string, string)>());
            }
        }

        private static bool ValidId(string id, HashSet<string> ids) =>
            !string.IsNullOrWhiteSpace(id) && id == id.Trim() && ids.Add(id);

        public static (CargoFit.Verdict Verdict, Result Plan) Assign(
            CargoFit.Feature? declared, IReadOnlyList<Tile> tiles, IReadOnlyList<Chamber> chambers)
        {
            var verdict = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (verdict != CargoFit.Verdict.Compatible)
                return (verdict, null);

            if (tiles == null || tiles.Count == 0 || chambers == null)
                return (verdict, new Result(Outcome.InvalidData));

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var required = new List<(string Id, int Mm)>();
            foreach (var tile in tiles)
            {
                if (!ValidId(tile.Id, ids) || tile.HeightMm <= 0 || tile.ClearanceMm < 0 ||
                    tile.HeightMm > int.MaxValue - tile.ClearanceMm)
                    return (verdict, new Result(Outcome.InvalidData));
                required.Add((tile.Id, tile.HeightMm + tile.ClearanceMm));
            }

            ids.Clear();
            var free = new List<Chamber>();
            foreach (var chamber in chambers)
            {
                if (!ValidId(chamber.Id, ids) || chamber.HeightMm <= 0)
                    return (verdict, new Result(Outcome.InvalidData));
                if (chamber.IsFree) free.Add(chamber);
            }

            required.Sort((a, b) => a.Mm != b.Mm
                ? b.Mm.CompareTo(a.Mm) : string.CompareOrdinal(a.Id, b.Id));
            free.Sort((a, b) => a.HeightMm != b.HeightMm
                ? b.HeightMm.CompareTo(a.HeightMm) : string.CompareOrdinal(b.Id, a.Id));

            // As requirements decrease, newly eligible chambers go on top.
            // Reverse ID order above puts the lowest ordinal ID first on Pop.
            var eligible = new Stack<string>();
            var pairs = new (string, string)[required.Count];
            int next = 0;
            for (int i = 0; i < required.Count; i++)
            {
                var tile = required[i];
                while (next < free.Count && free[next].HeightMm >= tile.Mm)
                    eligible.Push(free[next++].Id);
                if (eligible.Count == 0)
                    return (verdict, new Result(Outcome.NoSpace));
                pairs[i] = (tile.Id, eligible.Pop());
            }
            return (verdict, new Result(Outcome.Assigned, pairs));
        }
    }
}
