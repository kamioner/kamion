using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class PalletFreeRectangle
    {
        public enum Status { Unknown, Incompatible, InvalidInput, NoSpace, Found }

        // All distances in mm from the rear left corner, X right and Y towards the front.
        public readonly struct Rect
        {
            public readonly int X, Y, Width, Depth;

            public Rect(int x, int y, int width, int depth)
            {
                X = x;
                Y = y;
                Width = width;
                Depth = depth;
            }

            internal bool Inside(int width, int depth) =>
                X >= 0 && Y >= 0 && Width > 0 && Depth > 0 &&
                X <= width - Width && Y <= depth - Depth;

            // Both rectangles have passed Inside, so endpoints fit in int.
            internal bool Overlaps(Rect other) =>
                X < other.X + other.Width && other.X < X + Width &&
                Y < other.Y + other.Depth && other.Y < Y + Depth;
        }

        public static (Status Status, Rect? Placement) Find(
            CargoFit.Feature? declared, int floorWidth, int floorDepth,
            IReadOnlyList<Rect> occupied, int width, int depth)
        {
            switch (CargoFit.Check(CargoFit.Feature.Pallets, declared).Status)
            {
                case CargoFit.Verdict.Compatible: break;
                case CargoFit.Verdict.Incompatible: return (Status.Incompatible, null);
                default: return (Status.Unknown, null);
            }

            if (floorWidth <= 0 || floorDepth <= 0 || width <= 0 || depth <= 0 || occupied == null)
                return (Status.InvalidInput, null);

            var xs = new SortedSet<int> { 0 };
            var ys = new SortedSet<int> { 0 };
            for (int i = 0; i < occupied.Count; i++)
            {
                Rect r = occupied[i];
                if (!r.Inside(floorWidth, floorDepth) || IntersectsAny(r, occupied, i))
                    return (Status.InvalidInput, null);
                xs.Add(r.X + r.Width);
                ys.Add(r.Y + r.Depth);
            }

            // Sliding back and then left stops at the floor boundary or an occupied edge.
            foreach (int y in ys)
            {
                if (y > floorDepth - depth) break;
                foreach (int x in xs)
                {
                    if (x > floorWidth - width) break;
                    var candidate = new Rect(x, y, width, depth);
                    if (!IntersectsAny(candidate, occupied, occupied.Count))
                        return (Status.Found, candidate);
                }
            }
            return (Status.NoSpace, null);
        }

        static bool IntersectsAny(Rect candidate, IReadOnlyList<Rect> occupied, int count)
        {
            for (int i = 0; i < count; i++)
                if (candidate.Overlaps(occupied[i])) return true;
            return false;
        }
    }
}
