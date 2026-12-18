using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class PipeCaseMass
    {
        public readonly struct Piece
        {
            public readonly string Id;
            public readonly long Grams;

            public Piece(string id, long grams)
            {
                Id = id;
                Grams = grams;
            }
        }

        public enum Stage { None, Tare, Inserts, Piece }

        public readonly struct Result
        {
            public readonly long GrossGrams;
            public readonly long RemainingGrams;
            public readonly Stage FirstExcess;
            public readonly string FirstExcessId;
            public bool Fits => RemainingGrams >= 0;

            internal Result(long gross, long limit, Stage stage, string id)
            {
                GrossGrams = gross;
                RemainingGrams = limit - gross;
                FirstExcess = stage;
                FirstExcessId = id;
            }
        }

        // Invalid scenarios throw. A valid overload retains the full signed margin.
        // Inserts are a single batch. Repeated packing events refer to the same piece.
        public static (CargoFit.Verdict Status, Result? Mass) Check(
            CargoFit.Feature? declared, long tareGrams, long insertsGrams, long limitGrams,
            IReadOnlyList<Piece> definitions, IReadOnlyList<string> packingOrder)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (status != CargoFit.Verdict.Compatible) return (status, null);

            if (tareGrams < 0) throw new ArgumentOutOfRangeException(nameof(tareGrams));
            if (insertsGrams < 0) throw new ArgumentOutOfRangeException(nameof(insertsGrams));
            if (limitGrams <= 0) throw new ArgumentOutOfRangeException(nameof(limitGrams));
            if (definitions == null) throw new ArgumentNullException(nameof(definitions));
            if (packingOrder == null) throw new ArgumentNullException(nameof(packingOrder));

            var pieces = new Dictionary<string, long>(StringComparer.Ordinal);
            foreach (var piece in definitions)
            {
                if (string.IsNullOrWhiteSpace(piece.Id) || piece.Id != piece.Id.Trim())
                    throw new ArgumentException("Invalid piece ID.", nameof(definitions));
                if (piece.Grams <= 0) throw new ArgumentOutOfRangeException(nameof(definitions));
                pieces.Add(piece.Id, piece.Grams);
            }

            long gross = checked(tareGrams + insertsGrams);
            Stage first = tareGrams > limitGrams ? Stage.Tare :
                gross > limitGrams ? Stage.Inserts : Stage.None;
            string firstId = null;
            var packed = new HashSet<string>(StringComparer.Ordinal);
            foreach (string id in packingOrder)
            {
                if (id == null || !pieces.TryGetValue(id, out long grams))
                    throw new ArgumentException("Unknown piece ID.", nameof(packingOrder));
                if (!packed.Add(id)) continue;

                gross = checked(gross + grams);
                if (first == Stage.None && gross > limitGrams)
                {
                    first = Stage.Piece;
                    firstId = id;
                }
            }

            return (status, new Result(gross, limitGrams, first, firstId));
        }
    }
}
