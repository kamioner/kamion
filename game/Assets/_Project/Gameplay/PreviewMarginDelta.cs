using System.Collections.Generic;

namespace Game.Gameplay
{
    /// <summary>Immutable selection and PLN result at preview opening, shared by both skins.</summary>
    public readonly struct PreviewMarginDelta
    {
        public enum Status { VariantUnavailable, MissingEstimate, Compared }

        readonly OfferPreviewReturn selection;
        public decimal? OpeningResultPln { get; }

        PreviewMarginDelta(OfferPreviewReturn selection, decimal? openingResultPln)
        {
            this.selection = selection;
            OpeningResultPln = openingResultPln;
        }

        public static PreviewMarginDelta Capture(
            IReadOnlyList<(string OfferId, string VariantId, OfferMargin Margin)> rows, int index)
        {
            var key = OfferPreviewReturn.Capture(rows, index);
            return key.FindIndex(rows) < 0
                ? default
                : new PreviewMarginDelta(key, rows[index].Margin.ResultPln);
        }

        /// <summary>Missing or ambiguous selections follow FindIndex. Only Compared has a delta.</summary>
        public (Status State, decimal? DeltaPln) Compare(
            IReadOnlyList<(string OfferId, string VariantId, OfferMargin Margin)> rows)
        {
            int index = selection.FindIndex(rows);
            if (index < 0)
                return (Status.VariantUnavailable, null);

            decimal? delta = rows[index].Margin.ResultPln - OpeningResultPln;
            return (delta.HasValue ? Status.Compared : Status.MissingEstimate, delta);
        }
    }
}
