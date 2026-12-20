using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class FencingForks
    {
        public enum Status { Unknown, Incompatible, InvalidData, NoFit, Found }

        public readonly struct Pocket
        {
            public readonly int StartMm, EndMm;

            public Pocket(int startMm, int endMm)
            {
                StartMm = startMm;
                EndMm = endMm;
            }

            internal bool Valid => StartMm >= 0 && StartMm < EndMm;

            internal bool Contains(int edgeMm, int widthMm) =>
                edgeMm >= StartMm && (long)edgeMm + widthMm <= EndMm;
        }

        public readonly struct Offer
        {
            public readonly string Id;
            public readonly int LeftMm, RightMm;

            public Offer(string id, int leftMm, int rightMm)
            {
                Id = id;
                LeftMm = leftMm;
                RightMm = rightMm;
            }
        }

        // Coordinates are offsets from the pallet's left edge. Pockets may touch.
        public static (Status Status, Offer? Selected, int? SpacingMm) Select(
            CargoFit.Feature? declared, Pocket left, Pocket right, int widthMm,
            IReadOnlyList<Offer> offers)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status == CargoFit.Verdict.Unknown) return (Status.Unknown, null, null);
            if (fit.Status == CargoFit.Verdict.Incompatible) return (Status.Incompatible, null, null);

            if (!left.Valid || !right.Valid || left.EndMm > right.StartMm ||
                widthMm <= 0 || offers == null)
                return (Status.InvalidData, null, null);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            Offer? best = null;
            int spacing = 0;
            foreach (var offer in offers)
            {
                if (string.IsNullOrWhiteSpace(offer.Id) || !ids.Add(offer.Id) ||
                    offer.LeftMm < 0 || offer.RightMm <= offer.LeftMm)
                    return (Status.InvalidData, null, null);

                if (!left.Contains(offer.LeftMm, widthMm) || !right.Contains(offer.RightMm, widthMm))
                    continue;

                // Ordered nonnegative offsets guarantee the difference fits in Int32.
                int distance = offer.RightMm - offer.LeftMm;
                if (!best.HasValue || distance < spacing ||
                    (distance == spacing && string.CompareOrdinal(offer.Id, best.Value.Id) < 0))
                {
                    best = offer;
                    spacing = distance;
                }
            }

            if (!best.HasValue) return (Status.NoFit, null, null);
            return (Status.Found, best, spacing);
        }
    }
}
