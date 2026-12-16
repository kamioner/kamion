using System.Collections.Generic;

namespace Game.Gameplay
{
    public sealed class OfferBreakEvenList
    {
        public IReadOnlyList<(string OfferId, string VariantId)> Covered { get; }
        public IReadOnlyList<(string OfferId, string VariantId, decimal FuelShortfallPln)> Deficit { get; }
        public IReadOnlyList<(string OfferId, string VariantId)> Unpriced { get; }

        /// <summary>Preserves input order within each group. Zero shortfall includes break-even.</summary>
        public OfferBreakEvenList(IReadOnlyList<(string OfferId, string VariantId, OfferMargin Margin)> rows)
        {
            var covered = new List<(string, string)>();
            var deficit = new List<(string, string, decimal)>();
            var unpriced = new List<(string, string)>();

            foreach (var (offerId, variantId, margin) in rows)
            {
                decimal? shortfall = margin.FuelShortfallPln;
                if (!shortfall.HasValue)
                    unpriced.Add((offerId, variantId));
                else if (shortfall.Value == 0m)
                    covered.Add((offerId, variantId));
                else
                    deficit.Add((offerId, variantId, shortfall.Value));
            }

            Covered = covered.AsReadOnly();
            Deficit = deficit.AsReadOnly();
            Unpriced = unpriced.AsReadOnly();
        }
    }
}
