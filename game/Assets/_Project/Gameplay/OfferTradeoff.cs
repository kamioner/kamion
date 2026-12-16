using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace Game.Gameplay
{
    public sealed class OfferTradeoff
    {
        public IReadOnlyDictionary<string, IReadOnlyList<string>> BetterVariantIds { get; }
        public IReadOnlyList<string> Unpriced { get; }

        /// <summary>Supply unique variant IDs. Alternatives and unpriced IDs retain input order.</summary>
        public OfferTradeoff(IReadOnlyList<(string Id, OfferMargin Margin)> variants)
        {
            var priced = new List<(string Id, decimal Fuel, decimal Result)>();
            var unpriced = new List<string>();
            foreach (var (id, margin) in variants)
            {
                if (margin.FuelCostPln is decimal fuel && margin.ResultPln is decimal result)
                    priced.Add((id, fuel, result));
                else
                    unpriced.Add(id);
            }

            var better = new Dictionary<string, IReadOnlyList<string>>();
            foreach (var current in priced)
            {
                var ids = new List<string>();
                foreach (var other in priced)
                {
                    if (other.Result >= current.Result && other.Fuel <= current.Fuel
                        && (other.Result > current.Result || other.Fuel < current.Fuel))
                        ids.Add(other.Id);
                }
                better.Add(current.Id, ids.AsReadOnly());
            }

            BetterVariantIds = new ReadOnlyDictionary<string, IReadOnlyList<string>>(better);
            Unpriced = unpriced.AsReadOnly();
        }
    }
}
