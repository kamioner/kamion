using System;
using Footprint = Game.Gameplay.DockEnvelope.Footprint;

namespace Game.Gameplay
{
    public static class SideBay
    {
        public enum Side { Left, Right }

        // Left (-X) and right (+X) are local to each footprint looking along its +Z.
        // The caller supplies clearance of the marked trailer side (e.g. curtain open).
        public static bool CanLoad(Footprint bay, Side loadingEdge, Footprint trailer,
            Side markedSide, bool markedSideClear)
        {
            if (!markedSideClear || !Valid(loadingEdge) || !Valid(markedSide))
                return false;

            // DockEnvelope checks all corners and requires aligned forward hemispheres.
            // Opposite side labels require opposite headings for the normals to agree.
            if (loadingEdge != markedSide)
            {
                double delta = Math.IEEERemainder(trailer.Yaw - bay.Yaw, 2 * Math.PI);
                trailer = new Footprint(trailer.X, trailer.Z,
                    bay.Yaw + (delta - (delta < 0 ? -1 : 1) * Math.PI), trailer.Width, trailer.Length);
            }
            return DockEnvelope.Fits(bay, trailer, 0);
        }

        static bool Valid(Side side) => side == Side.Left || side == Side.Right;
    }
}
