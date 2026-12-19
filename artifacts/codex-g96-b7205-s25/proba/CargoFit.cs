using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class CargoFit
    {
        [Flags]
        public enum Feature
        {
            None = 0,
            Pallets = 1,
            Refrigeration = 2,
            LooseBulk = 4
        }

        public enum Verdict { Unknown, Compatible, Incompatible }

        // Null means the entire declaration is unavailable. None is an explicit empty set.
        public static (Verdict Status, IReadOnlyList<Feature> Missing) Check(
            Feature? required, Feature? declared)
        {
            const Feature known = Feature.Pallets | Feature.Refrigeration | Feature.LooseBulk;
            if (!required.HasValue || !declared.HasValue ||
                ((required.Value | declared.Value) & ~known) != Feature.None)
                return (Verdict.Unknown, Array.Empty<Feature>());

            Feature missing = required.Value & ~declared.Value;
            if (missing == Feature.None)
                return (Verdict.Compatible, Array.Empty<Feature>());

            var features = new List<Feature>();
            foreach (Feature feature in Enum.GetValues(typeof(Feature)))
                if ((missing & feature) != Feature.None) features.Add(feature);
            return (Verdict.Incompatible, features);
        }
    }
}
