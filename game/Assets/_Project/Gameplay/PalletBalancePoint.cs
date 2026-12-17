using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class PalletBalancePoint
    {
        public enum Status { Unknown, Incompatible, Invalid, Empty, Calculated }

        // Left rear corner in mm, x rightward, y into the trailer.
        public readonly struct Item
        {
            public readonly int Xmm, Ymm, WidthMm, LengthMm, MassKg;

            public Item(int xMm, int yMm, int widthMm, int lengthMm, int massKg)
            {
                Xmm = xMm;
                Ymm = yMm;
                WidthMm = widthMm;
                LengthMm = lengthMm;
                MassKg = massKg;
            }

            internal bool Fits(int width, int length) =>
                Xmm >= 0 && Ymm >= 0 && WidthMm > 0 && LengthMm > 0 && MassKg > 0 &&
                Xmm <= width - WidthMm && Ymm <= length - LengthMm;

            // Both rectangles have already passed Fits, so their endpoints fit in int.
            internal bool Overlaps(Item other) =>
                Xmm < other.Xmm + other.WidthMm && other.Xmm < Xmm + WidthMm &&
                Ymm < other.Ymm + other.LengthMm && other.Ymm < Ymm + LengthMm;
        }

        public readonly struct Point
        {
            public readonly decimal Xmm, Ymm, OffsetMm;

            internal Point(decimal x, decimal y, decimal offset)
            {
                Xmm = x;
                Ymm = y;
                OffsetMm = offset;
            }
        }

        public static (Status Status, Point? Center) Calculate(CargoFit.Feature? declared,
            int floorWidthMm, int floorLengthMm, IReadOnlyList<Item> items)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status == CargoFit.Verdict.Incompatible) return (Status.Incompatible, null);
            if (fit.Status != CargoFit.Verdict.Compatible) return (Status.Unknown, null);
            if (floorWidthMm <= 0 || floorLengthMm <= 0 || items == null)
                return (Status.Invalid, null);
            if (items.Count == 0) return (Status.Empty, null);

            // Doubled moments retain half-mm centers. Even 2 * int.MaxValue^3 fits decimal.
            decimal kg = 0, twiceX = 0, twiceY = 0;
            for (int i = 0; i < items.Count; i++)
            {
                Item item = items[i];
                if (!item.Fits(floorWidthMm, floorLengthMm)) return (Status.Invalid, null);
                for (int j = 0; j < i; j++)
                    if (item.Overlaps(items[j])) return (Status.Invalid, null);

                kg += item.MassKg;
                twiceX += (2m * item.Xmm + item.WidthMm) * item.MassKg;
                twiceY += (2m * item.Ymm + item.LengthMm) * item.MassKg;
            }

            // Positive to the right. Subtract before division to preserve mirror symmetry.
            return (Status.Calculated, new Point(twiceX / (2 * kg), twiceY / (2 * kg),
                (twiceX - floorWidthMm * kg) / (2 * kg)));
        }
    }
}
