using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class MiniGolfArch
    {
        public enum Outcome { InvalidData, NoFit, Selected }
        public enum Orientation { Straight, QuarterTurn }

        public readonly struct Size
        {
            public readonly int WidthMm, DepthMm, HeightMm;

            public Size(int widthMm, int depthMm, int heightMm)
            {
                WidthMm = widthMm;
                DepthMm = depthMm;
                HeightMm = heightMm;
            }

            internal bool Valid => WidthMm > 0 && DepthMm > 0 && HeightMm > 0;
        }

        public readonly struct Crate
        {
            public readonly string Id;
            public readonly Size Interior;
            public readonly long TareG;
            public readonly bool IsEmpty;

            public Crate(string id, Size interior, long tareG, bool isEmpty)
            {
                Id = id;
                Interior = interior;
                TareG = tareG;
                IsEmpty = isEmpty;
            }
        }

        public static (CargoFit.Verdict Verdict, Outcome? Status, Crate? Selected, Orientation? Rotation)
            Choose(CargoFit.Feature? declared, Size arch, int clearanceMm, IReadOnlyList<Crate> crates)
        {
            var verdict = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (verdict != CargoFit.Verdict.Compatible)
                return (verdict, null, null, null);
            if (!arch.Valid || clearanceMm < 0 || crates == null)
                return (verdict, Outcome.InvalidData, null, null);

            // Widen before doubling so even maximum int dimensions compare exactly.
            long margin = 2L * clearanceMm;
            long width = arch.WidthMm + margin;
            long depth = arch.DepthMm + margin;
            long height = arch.HeightMm + margin;
            var ids = new HashSet<string>(StringComparer.Ordinal);
            Crate? best = null;
            Orientation? rotation = null;
            foreach (var crate in crates)
            {
                var box = crate.Interior;
                if (string.IsNullOrWhiteSpace(crate.Id) || !ids.Add(crate.Id) ||
                    !box.Valid || crate.TareG <= 0)
                    return (verdict, Outcome.InvalidData, null, null);

                if (!crate.IsEmpty || height > box.HeightMm) continue;
                Orientation turn;
                if (width <= box.WidthMm && depth <= box.DepthMm)
                    turn = Orientation.Straight;
                else if (depth <= box.WidthMm && width <= box.DepthMm)
                    turn = Orientation.QuarterTurn;
                else
                    continue;

                if (best.HasValue)
                {
                    int order = crate.TareG.CompareTo(best.Value.TareG);
                    if (order == 0) order = turn.CompareTo(rotation.Value);
                    if (order == 0) order = string.CompareOrdinal(crate.Id, best.Value.Id);
                    if (order >= 0) continue;
                }
                best = crate;
                rotation = turn;
            }
            return (verdict, best.HasValue ? Outcome.Selected : Outcome.NoFit, best, rotation);
        }
    }
}
