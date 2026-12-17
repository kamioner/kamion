using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class GritLoaderSlot
    {
        public enum Outcome { Unknown, Incompatible, InvalidInput, NoSlot, Scheduled }

        // Rezerwacje i przestoje blokują tę samą ładowarkę w [StartMinute, EndMinute).
        public readonly struct Block
        {
            public readonly string Id;
            public readonly long StartMinute;
            public readonly long EndMinute;

            public Block(string id, long startMinute, long endMinute)
            {
                Id = id;
                StartMinute = startMinute;
                EndMinute = endMinute;
            }
        }

        public static (Outcome Status, long? StartMinute, long? EndMinute) Find(
            CargoFit.Feature? declared, long arrivalMinute, long closingMinute,
            long serviceMinutes, IReadOnlyList<Block> blocks)
        {
            var fit = CargoFit.Check(CargoFit.Feature.LooseBulk, declared);
            if (fit.Status == CargoFit.Verdict.Unknown)
                return (Outcome.Unknown, null, null);
            if (fit.Status == CargoFit.Verdict.Incompatible)
                return (Outcome.Incompatible, null, null);

            if (arrivalMinute < 0 || closingMinute < 0 || serviceMinutes <= 0 || blocks == null)
                return (Outcome.InvalidInput, null, null);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var ordered = new List<Block>(blocks.Count);
            foreach (var block in blocks)
            {
                if (string.IsNullOrWhiteSpace(block.Id) || !ids.Add(block.Id) ||
                    block.StartMinute < 0 || block.EndMinute <= block.StartMinute)
                    return (Outcome.InvalidInput, null, null);

                if (block.EndMinute > arrivalMinute && block.StartMinute < closingMinute)
                    ordered.Add(block);
            }

            ordered.Sort((a, b) =>
            {
                int byStart = a.StartMinute.CompareTo(b.StartMinute);
                return byStart != 0 ? byStart : string.CompareOrdinal(a.Id, b.Id);
            });

            long start = arrivalMinute;
            foreach (var block in ordered)
            {
                if (block.StartMinute - start >= serviceMinutes)
                    break;
                // Koniec sumy blokad nigdy się nie cofa, nawet przy zagnieżdżeniu.
                start = Math.Max(start, block.EndMinute);
            }

            // Porównanie różnicy przed dodawaniem chroni też granicę long.MaxValue.
            if (closingMinute - start < serviceMinutes)
                return (Outcome.NoSlot, null, null);

            return (Outcome.Scheduled, start, checked(start + serviceMinutes));
        }
    }
}
