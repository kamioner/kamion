using System;
using System.Collections.Generic;
using Game.UI.Skins;

namespace Game.UI
{
    /// <summary>One instance per offers screen session. Discard on profile change.</summary>
    public sealed class Wave27OfferFilter
    {
        public string CustomerKey { get; private set; }
        string selectedId;

        public void BeforeMap(string customerKey, DispatchModel model)
        {
            CustomerKey = customerKey;
            selectedId = model.Selected;
        }

        public void Clear()
        {
            CustomerKey = null;
            selectedId = null;
        }

        // Supply fresh eligible offers, including when rebuilding after Clear().
        public void Restore(DispatchModel model,
            IEnumerable<(string Id, string CustomerKey, string Label)> offers,
            string current, string notice, Action<string> choose)
        {
            var ids = new List<string>();
            var labels = new List<string>();
            foreach (var offer in offers)
            {
                if (CustomerKey != null && offer.CustomerKey != CustomerKey) continue;
                ids.Add(offer.Id);
                labels.Add(offer.Label);
            }

            model.Sync(ids.ToArray(), labels.ToArray(), current, notice, choose);
            model.Select(selectedId);
            selectedId = model.Selected;
        }
    }
}
