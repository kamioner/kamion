namespace Game.Gameplay
{
    /// <summary>Changes in PLN when replacing the selected offer with the alternative.</summary>
    public readonly struct OfferPairChoice
    {
        public decimal PaymentDeltaPln { get; }
        public decimal? FuelCostDeltaPln { get; }
        public decimal? ResultDeltaPln { get; }

        OfferPairChoice(OfferMargin selected, OfferMargin alternative)
        {
            PaymentDeltaPln = alternative.PaymentPln - selected.PaymentPln;
            FuelCostDeltaPln = alternative.FuelCostPln - selected.FuelCostPln;
            ResultDeltaPln = alternative.ResultPln - selected.ResultPln;
        }

        public static OfferPairChoice? Compare(OfferMargin? selected, OfferMargin? alternative)
        {
            if (!selected.HasValue || !alternative.HasValue)
                return null;

            return new OfferPairChoice(selected.Value, alternative.Value);
        }
    }
}
