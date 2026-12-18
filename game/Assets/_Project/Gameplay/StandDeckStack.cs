using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class StandDeckStack
    {
        public readonly struct Deck
        {
            public readonly string Id;
            public readonly long HeightMm;
            public readonly long MassG;

            public Deck(string id, long heightMm, long massG)
            {
                Id = id;
                HeightMm = heightMm;
                MassG = massG;
            }
        }

        [Flags]
        public enum Refusal { None = 0, Height = 1, GrossMass = 2 }

        public readonly struct StackResult
        {
            public readonly int PrefixLength;
            public readonly long HeightMm;
            public readonly long GrossMassG;
            public readonly Refusal Reasons;

            internal StackResult(int prefixLength, long heightMm, long grossMassG, Refusal reasons)
            {
                PrefixLength = prefixLength;
                HeightMm = heightMm;
                GrossMassG = grossMassG;
                Reasons = reasons;
            }
        }

        // A zero-length prefix still includes the pallet. Invalid input throws;
        // a capacity refusal leaves the last accepted totals unchanged.
        public static (CargoFit.Verdict Status, StackResult? Result) Evaluate(
            CargoFit.Feature? declared, IReadOnlyList<Deck> decks,
            long palletHeightMm, long palletMassG, long spacerHeightMm, long spacerMassG,
            long maxHeightMm, long maxGrossMassG)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (fit.Status, null);

            if (decks == null) throw new ArgumentNullException(nameof(decks));
            if (palletHeightMm <= 0) throw new ArgumentOutOfRangeException(nameof(palletHeightMm));
            if (palletMassG <= 0) throw new ArgumentOutOfRangeException(nameof(palletMassG));
            if (spacerHeightMm < 0) throw new ArgumentOutOfRangeException(nameof(spacerHeightMm));
            if (spacerMassG < 0) throw new ArgumentOutOfRangeException(nameof(spacerMassG));
            if (maxHeightMm <= 0) throw new ArgumentOutOfRangeException(nameof(maxHeightMm));
            if (maxGrossMassG <= 0) throw new ArgumentOutOfRangeException(nameof(maxGrossMassG));

            // Validate even the suffix that might never be loaded.
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var deck in decks)
            {
                if (string.IsNullOrWhiteSpace(deck.Id) || !ids.Add(deck.Id))
                    throw new ArgumentException("Expected unique, non-blank deck IDs.", nameof(decks));
                if (deck.HeightMm <= 0 || deck.MassG <= 0)
                    throw new ArgumentOutOfRangeException(nameof(decks));
            }

            long height = palletHeightMm;
            long mass = palletMassG;
            int count = 0;
            var reasons = Exceeded(height, mass);
            while (count < decks.Count && reasons == Refusal.None)
            {
                var deck = decks[count];
                long nextHeight = checked(height + deck.HeightMm + (count == 0 ? 0 : spacerHeightMm));
                long nextMass = checked(mass + deck.MassG + (count == 0 ? 0 : spacerMassG));
                reasons = Exceeded(nextHeight, nextMass);
                if (reasons != Refusal.None) break;

                height = nextHeight;
                mass = nextMass;
                count++;
            }
            return (fit.Status, new StackResult(count, height, mass, reasons));

            Refusal Exceeded(long h, long m)
            {
                var flags = Refusal.None;
                if (h > maxHeightMm) flags |= Refusal.Height;
                if (m > maxGrossMassG) flags |= Refusal.GrossMass;
                return flags;
            }
        }
    }
}
