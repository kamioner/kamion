using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class KilnTileSpacers
    {
        public readonly struct Tile
        {
            public readonly string Id;
            public readonly int ThicknessMm;

            public Tile(string id, int thicknessMm)
            {
                Id = id;
                ThicknessMm = thicknessMm;
            }
        }

        public sealed class Crate
        {
            public IReadOnlyList<string> TileIds { get; }
            public int UsedMm { get; }
            public int SpacerCount => TileIds.Count - 1;
            public int MatCount => 2;

            internal Crate(List<string> ids, long usedMm)
            {
                TileIds = ids.AsReadOnly();
                UsedMm = checked((int)usedMm);
            }
        }

        public enum Outcome { Blocked, InvalidData, Infeasible, Packed }

        public sealed class Result
        {
            public CargoFit.Verdict Verdict { get; }
            public Outcome Status { get; }
            public IReadOnlyList<Crate> Crates { get; }
            public string OversizedTileId { get; }

            internal Result(CargoFit.Verdict verdict, Outcome status,
                List<Crate> crates = null, string oversizedTileId = null)
            {
                Verdict = verdict;
                Status = status;
                Crates = crates?.AsReadOnly();
                OversizedTileId = oversizedTileId;
            }
        }

        // Each ID denotes one physical tile. Only a complete plan exposes crates.
        public static Result Pack(CargoFit.Feature? declared, IReadOnlyList<Tile> tiles,
            int depthMm, int matMm, int spacerMm)
        {
            var verdict = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (verdict != CargoFit.Verdict.Compatible)
                return new Result(verdict, Outcome.Blocked);

            if (tiles == null || tiles.Count == 0 || depthMm <= 0 || matMm <= 0 || spacerMm <= 0)
                return new Result(verdict, Outcome.InvalidData);

            // Validate the entire manifest before reporting physical infeasibility.
            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (var tile in tiles)
            {
                if (string.IsNullOrWhiteSpace(tile.Id) || tile.Id != tile.Id.Trim() ||
                    !seen.Add(tile.Id) || tile.ThicknessMm <= 0)
                    return new Result(verdict, Outcome.InvalidData);
            }

            long mats = 2L * matMm;
            var crates = new List<Crate>();
            var ids = new List<string>();
            long used = mats;
            foreach (var tile in tiles)
            {
                long single = mats + tile.ThicknessMm;
                if (single > depthMm)
                    return new Result(verdict, Outcome.Infeasible, oversizedTileId: tile.Id);

                long next = used + (ids.Count == 0 ? 0 : spacerMm) + tile.ThicknessMm;
                if (next > depthMm)
                {
                    crates.Add(new Crate(ids, used));
                    ids = new List<string>();
                    next = single;
                }
                ids.Add(tile.Id);
                used = next;
            }
            crates.Add(new Crate(ids, used));
            return new Result(verdict, Outcome.Packed, crates);
        }
    }
}
