using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public readonly struct RampWithdrawal
    {
        public string OfferId { get; }
        public string RampId { get; }
        public bool? WasOpen { get; }
        public bool? IsOpen { get; }

        /// <summary>Temporal coincidence only. Null means either observation is missing.</summary>
        public bool? CoincidesWithClosure => WasOpen.HasValue && IsOpen.HasValue
            ? WasOpen.Value && !IsOpen.Value : (bool?)null;

        RampWithdrawal(string offerId, string rampId, bool? wasOpen, bool? isOpen)
        {
            OfferId = offerId;
            RampId = rampId;
            WasOpen = wasOpen;
            IsOpen = isOpen;
        }

        public static IReadOnlyList<RampWithdrawal> ChangesSince(
            BackhaulIndex current, BackhaulIndex previous, string deliveryCompanyId, string baseCompanyId,
            IReadOnlyDictionary<string, string> rampByOffer,
            IReadOnlyDictionary<string, bool> openBefore, IReadOnlyDictionary<string, bool> openAfter)
        {
            if (current == null) throw new ArgumentNullException(nameof(current));
            var ids = current.ChangesSince(previous, deliveryCompanyId, baseCompanyId).Withdrawn;
            var result = new List<RampWithdrawal>(ids.Count);
            foreach (var id in ids)
            {
                if (rampByOffer == null || !rampByOffer.TryGetValue(id, out var ramp)
                    || string.IsNullOrWhiteSpace(ramp))
                    result.Add(new RampWithdrawal(id, null, null, null));
                else
                    result.Add(new RampWithdrawal(id, ramp, Read(openBefore, ramp), Read(openAfter, ramp)));
            }
            return result.AsReadOnly();
        }

        static bool? Read(IReadOnlyDictionary<string, bool> states, string ramp) =>
            states != null && states.TryGetValue(ramp, out var open) ? open : (bool?)null;
    }
}
