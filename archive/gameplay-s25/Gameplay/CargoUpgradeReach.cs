using System;
using System.Collections.Generic;
using Feature = Game.Gameplay.CargoFit.Feature;
using Verdict = Game.Gameplay.CargoFit.Verdict;

namespace Game.Gameplay
{
    /// <summary>Equipment fit only. The caller retains all customer eligibility rules.</summary>
    public static class CargoUpgradeReach
    {
        public readonly struct Result
        {
            public readonly bool DeclarationKnown;
            public readonly IReadOnlyList<(string Id, Verdict Status)> Baseline;
            public readonly IReadOnlyList<(Feature Added, IReadOnlyList<string> OfferIds)> Upgrades;

            internal Result(bool known, List<(string, Verdict)> baseline,
                List<(Feature, IReadOnlyList<string>)> upgrades)
            {
                DeclarationKnown = known;
                Baseline = baseline.AsReadOnly();
                Upgrades = upgrades.AsReadOnly();
            }
        }

        /// <summary>One independent simulation per absent feature. IDs retain first matching order.</summary>
        public static Result Evaluate(Feature? declared, IReadOnlyList<(string Id, Feature? Required)> offers)
        {
            if (offers == null) throw new ArgumentNullException(nameof(offers));

            var baseline = new List<(string Id, Verdict Status)>(offers.Count);
            var upgrades = new List<(Feature, IReadOnlyList<string>)>();
            foreach (var offer in offers)
                baseline.Add((offer.Id, CargoFit.Check(offer.Required, declared).Status));

            if (CargoFit.Check(Feature.None, declared).Status == Verdict.Unknown)
                return new Result(false, baseline, upgrades);

            foreach (Feature added in Enum.GetValues(typeof(Feature)))
            {
                if (added == Feature.None || (declared.Value & added) != Feature.None) continue;

                var ids = new List<string>();
                var seen = new HashSet<string>(StringComparer.Ordinal);
                for (int i = 0; i < offers.Count; i++)
                {
                    if (baseline[i].Status != Verdict.Incompatible) continue;
                    var offer = offers[i];
                    if (CargoFit.Check(offer.Required, declared.Value | added).Status == Verdict.Compatible
                        && seen.Add(offer.Id))
                        ids.Add(offer.Id);
                }
                upgrades.Add((added, ids.AsReadOnly()));
            }
            return new Result(true, baseline, upgrades);
        }
    }
}
