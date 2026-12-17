using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class PalletStackSupport
    {
        public readonly struct Pallet
        {
            public readonly string Id;
            public readonly long MassKg;
            public readonly long LimitKg;
            public readonly bool Stackable;

            public Pallet(string id, long massKg, long limitKg, bool stackable)
            {
                Id = id;
                MassKg = massKg;
                LimitKg = limitKg;
                Stackable = stackable;
            }
        }

        public readonly struct Load
        {
            public readonly string Id;
            public readonly long AboveKg;
            public readonly bool Overloaded;
            public readonly bool StackingViolation;

            internal Load(Pallet pallet, long aboveKg)
            {
                Id = pallet.Id;
                AboveKg = aboveKg;
                Overloaded = aboveKg > pallet.LimitKg;
                StackingViolation = !pallet.Stackable && aboveKg > 0;
            }
        }

        // Status describes equipment only. Loads retain the input order, bottom first.
        public static (CargoFit.Verdict Status, IReadOnlyList<Load> Loads) Check(
            CargoFit.Feature? declared, IReadOnlyList<Pallet> bottomUp)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (fit.Status, Array.Empty<Load>());

            if (bottomUp == null) throw new ArgumentNullException(nameof(bottomUp));
            if (bottomUp.Count == 0) throw new ArgumentException("Empty stack.", nameof(bottomUp));

            var loads = new Load[bottomUp.Count];
            var ids = new HashSet<string>(StringComparer.Ordinal);
            long aboveKg = 0;
            for (int i = loads.Length - 1; i >= 0; i--)
            {
                Pallet pallet = bottomUp[i];
                if (string.IsNullOrWhiteSpace(pallet.Id) || !ids.Add(pallet.Id))
                    throw new ArgumentException($"Missing or duplicate ID at index {i}.", nameof(bottomUp));
                if (pallet.MassKg <= 0 || pallet.LimitKg < 0)
                    throw new ArgumentOutOfRangeException(nameof(bottomUp), $"Invalid mass or limit at index {i}.");

                loads[i] = new Load(pallet, aboveKg);
                if (i > 0) aboveKg = checked(aboveKg + pallet.MassKg);
            }
            return (fit.Status, Array.AsReadOnly(loads));
        }
    }
}
