using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class VeloPartsCable
    {
        public readonly struct Piece
        {
            public readonly string Id;
            public readonly string Kind;
            public readonly long LengthMm;

            public Piece(string id, string kind, long lengthMm)
            {
                Id = id;
                Kind = kind;
                LengthMm = lengthMm;
            }
        }

        public readonly struct Cut
        {
            public readonly Piece Segment;
            public readonly string SpoolId;
            public readonly long LossMm;
            public readonly long RemainingMm;

            internal Cut(Piece segment, string spoolId, long lossMm, long remainingMm)
            {
                Segment = segment;
                SpoolId = spoolId;
                LossMm = lossMm;
                RemainingMm = remainingMm;
            }
        }

        public sealed class Plan
        {
            public IReadOnlyList<Cut> Cuts { get; }
            public IReadOnlyList<Piece> Remainders { get; }
            public IReadOnlyList<Piece> Unfulfilled { get; }

            internal Plan(List<Cut> cuts, List<Piece> stock, List<Piece> unfulfilled)
            {
                Cuts = cuts.AsReadOnly();
                Remainders = stock.AsReadOnly();
                Unfulfilled = unfulfilled.AsReadOnly();
            }
        }

        // Invalid definitions throw. A valid shortage leaves the segment unfulfilled.
        public static (CargoFit.Verdict Status, Plan Result) ForPallets(
            CargoFit.Feature? declared, IReadOnlyList<Piece> spools,
            IReadOnlyList<Piece> segments, long lossMm)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (status != CargoFit.Verdict.Compatible) return (status, null);
            if (lossMm < 0) throw new ArgumentOutOfRangeException(nameof(lossMm));

            var stock = Validate(spools, nameof(spools), 0);
            var requests = Validate(segments, nameof(segments), lossMm);
            stock.Sort((a, b) => string.CompareOrdinal(a.Id, b.Id));
            var cuts = new List<Cut>();
            var unfulfilled = new List<Piece>();
            foreach (var segment in requests)
            {
                long needed = checked(segment.LengthMm + lossMm);
                int best = -1;
                // With constant demand, the shortest fitting spool leaves the least waste.
                // Keep the first equal candidate in ordinal ID order.
                for (int i = 0; i < stock.Count; i++)
                {
                    var spool = stock[i];
                    if (spool.Kind != segment.Kind || spool.LengthMm < needed) continue;
                    if (best < 0 || spool.LengthMm < stock[best].LengthMm) best = i;
                }

                if (best < 0)
                {
                    unfulfilled.Add(segment);
                    continue;
                }

                var selected = stock[best];
                long left = selected.LengthMm - needed;
                stock[best] = new Piece(selected.Id, selected.Kind, left);
                cuts.Add(new Cut(segment, selected.Id, lossMm, left));
            }
            return (status, new Plan(cuts, stock, unfulfilled));
        }

        private static List<Piece> Validate(IReadOnlyList<Piece> input, string name, long lossMm)
        {
            if (input == null) throw new ArgumentNullException(name);
            var ids = new HashSet<string>(StringComparer.Ordinal);
            var copy = new List<Piece>(input.Count);
            foreach (var item in input)
            {
                if (string.IsNullOrWhiteSpace(item.Id) || item.Id != item.Id.Trim() ||
                    string.IsNullOrWhiteSpace(item.Kind) || item.Kind != item.Kind.Trim() ||
                    !ids.Add(item.Id))
                    throw new ArgumentException("Expected unique IDs and nonblank, trimmed IDs and kinds.", name);
                if (item.LengthMm <= 0 || item.LengthMm > long.MaxValue - lossMm)
                    throw new ArgumentOutOfRangeException(name);
                copy.Add(item);
            }
            return copy;
        }
    }
}
