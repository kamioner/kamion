using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class ArchiveCrates
    {
        public readonly struct Box
        {
            public readonly string Id;
            public readonly long WidthMm;
            public readonly long MassG;

            public Box(string id, long widthMm, long massG)
            {
                Id = id;
                WidthMm = widthMm;
                MassG = massG;
            }
        }

        public sealed class Crate
        {
            public IReadOnlyList<string> BoxIds { get; }
            public long FreeWidthMm { get; }
            public long FreeMassG { get; }

            internal Crate(List<string> ids, long freeWidthMm, long freeMassG)
            {
                BoxIds = ids.AsReadOnly();
                FreeWidthMm = freeWidthMm;
                FreeMassG = freeMassG;
            }
        }

        public enum Outcome { InvalidData, Infeasible, Packed }

        // Brak zgodności paletowej oznacza brak oceny manifestu i planu.
        public static (CargoFit.Verdict Verdict, Outcome? Status, IReadOnlyList<Crate> Crates) Pack(
            CargoFit.Feature? declared, long widthMm, long maxMassG, IReadOnlyList<Box> boxes)
        {
            var verdict = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (verdict != CargoFit.Verdict.Compatible)
                return (verdict, null, null);
            if (widthMm <= 0 || maxMassG <= 0 || boxes == null)
                return (verdict, Outcome.InvalidData, null);

            var seen = new HashSet<string>(StringComparer.Ordinal);
            bool oversized = false;
            foreach (var box in boxes)
            {
                if (string.IsNullOrWhiteSpace(box.Id) || !seen.Add(box.Id) ||
                    box.WidthMm <= 0 || box.MassG <= 0)
                    return (verdict, Outcome.InvalidData, null);
                oversized |= box.WidthMm > widthMm || box.MassG > maxMassG;
            }
            if (oversized)
                return (verdict, Outcome.Infeasible, null);

            var crates = new List<Crate>();
            var ids = new List<string>();
            long freeWidth = widthMm, freeMass = maxMassG;
            foreach (var box in boxes)
            {
                // Odejmowanie od wolnego miejsca chroni przed przepełnieniem sum.
                if (box.WidthMm > freeWidth || box.MassG > freeMass)
                {
                    crates.Add(new Crate(ids, freeWidth, freeMass));
                    ids = new List<string>();
                    freeWidth = widthMm;
                    freeMass = maxMassG;
                }
                ids.Add(box.Id);
                freeWidth -= box.WidthMm;
                freeMass -= box.MassG;
            }
            if (ids.Count > 0)
                crates.Add(new Crate(ids, freeWidth, freeMass));
            return (verdict, Outcome.Packed, crates.AsReadOnly());
        }
    }
}
