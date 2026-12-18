using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class CinemaRamp
    {
        public readonly struct Platform
        {
            public readonly int WidthMm, DepthMm, LeftMm, RightMm, FrontMm, RearMm;
            public readonly long MaxGrossG;

            public Platform(int widthMm, int depthMm, int leftMm, int rightMm,
                int frontMm, int rearMm, long maxGrossG)
            {
                WidthMm = widthMm;
                DepthMm = depthMm;
                LeftMm = leftMm;
                RightMm = rightMm;
                FrontMm = frontMm;
                RearMm = rearMm;
                MaxGrossG = maxGrossG;
            }
        }

        public readonly struct Crate
        {
            public readonly string Id;
            public readonly int WidthMm, DepthMm;
            public readonly long GrossG;
            public readonly bool AllowQuarterTurn;

            public Crate(string id, int widthMm, int depthMm, long grossG, bool allowQuarterTurn)
            {
                Id = id;
                WidthMm = widthMm;
                DepthMm = depthMm;
                GrossG = grossG;
                AllowQuarterTurn = allowQuarterTurn;
            }
        }

        public enum Entry { Straight, QuarterTurn, TooLarge, Overweight }

        // A blocked course has null entries. Invalid compatible input throws ArgumentException.
        public static (CargoFit.Verdict Status, IReadOnlyList<(string Id, Entry Outcome)> Entries)
            Check(CargoFit.Feature? declared, Platform platform, IReadOnlyList<Crate> crates)
        {
            var verdict = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (verdict != CargoFit.Verdict.Compatible)
                return (verdict, null);

            long width = (long)platform.WidthMm - platform.LeftMm - platform.RightMm;
            long depth = (long)platform.DepthMm - platform.FrontMm - platform.RearMm;
            if (platform.LeftMm < 0 || platform.RightMm < 0 ||
                platform.FrontMm < 0 || platform.RearMm < 0 ||
                width <= 0 || depth <= 0 || platform.MaxGrossG <= 0)
                throw new ArgumentException("Invalid usable area or load limit.", nameof(platform));

            if (crates == null) throw new ArgumentNullException(nameof(crates));
            if (crates.Count == 0) throw new ArgumentException("No crates.", nameof(crates));

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var entries = new (string Id, Entry Outcome)[crates.Count];
            for (int i = 0; i < entries.Length; i++)
            {
                Crate crate = crates[i];
                if (string.IsNullOrWhiteSpace(crate.Id) || crate.Id.Trim() != crate.Id ||
                    !ids.Add(crate.Id) || crate.WidthMm <= 0 || crate.DepthMm <= 0 || crate.GrossG <= 0)
                    throw new ArgumentException($"Invalid or duplicate crate at index {i}.", nameof(crates));

                Entry outcome;
                if (crate.GrossG > platform.MaxGrossG)
                    outcome = Entry.Overweight;
                else if (crate.WidthMm <= width && crate.DepthMm <= depth)
                    outcome = Entry.Straight;
                else if (crate.AllowQuarterTurn && crate.DepthMm <= width && crate.WidthMm <= depth)
                    outcome = Entry.QuarterTurn;
                else
                    outcome = Entry.TooLarge;

                entries[i] = (crate.Id, outcome);
            }
            return (verdict, Array.AsReadOnly(entries));
        }
    }
}
