using System.Collections.Generic;

namespace Game.Gameplay
{
    /// <summary>Selection only. A preview never accepts an offer.</summary>
    public readonly struct OfferPreviewReturn
    {
        readonly string offerId;
        readonly string variantId;

        OfferPreviewReturn(string offerId, string variantId)
        {
            this.offerId = offerId;
            this.variantId = variantId;
        }

        public static OfferPreviewReturn Capture(
            IReadOnlyList<(string OfferId, string VariantId, OfferMargin Margin)> rows, int index)
        {
            if (rows == null || index < 0 || index >= rows.Count)
                return default;

            var row = rows[index];
            var selection = new OfferPreviewReturn(row.OfferId, row.VariantId);
            return selection.FindIndex(rows) == index ? selection : default;
        }

        /// <summary>Returns -1 for a missing or ambiguous key. Prices may change during preview.</summary>
        public int FindIndex(IReadOnlyList<(string OfferId, string VariantId, OfferMargin Margin)> rows)
        {
            if (rows == null || string.IsNullOrWhiteSpace(offerId) || string.IsNullOrWhiteSpace(variantId))
                return -1;

            int match = -1;
            for (int i = 0; i < rows.Count; i++)
            {
                var row = rows[i];
                if (row.OfferId != offerId || row.VariantId != variantId)
                    continue;
                if (match >= 0)
                    return -1;
                match = i;
            }
            return match;
        }
    }
}
