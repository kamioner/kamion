using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class MiniGolfRolls
    {
        public readonly struct Piece
        {
            public readonly string Id;
            public readonly int WidthMm;
            public readonly int LengthMm;

            public Piece(string id, int widthMm, int lengthMm)
            {
                Id = id;
                WidthMm = widthMm;
                LengthMm = lengthMm;
            }
        }

        public sealed class Plan
        {
            public IReadOnlyList<(string StripId, string RollId, int RemainingMm)> Cuts { get; }
            public IReadOnlyList<string> Missing { get; }

            internal Plan(List<(string, string, int)> cuts, List<string> missing)
            {
                Cuts = cuts.AsReadOnly();
                Missing = missing.AsReadOnly();
            }
        }

        public static (CargoFit.Verdict Status, Plan Result) Allocate(
            CargoFit.Feature? declared, IReadOnlyList<Piece> rolls,
            IReadOnlyList<Piece> strips, int lossPerCutMm)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (fit.Status, null);

            if (lossPerCutMm < 0)
                throw new ArgumentOutOfRangeException(nameof(lossPerCutMm));
            Validate(rolls, nameof(rolls));
            Validate(strips, nameof(strips));

            var remaining = new int[rolls.Count];
            for (int i = 0; i < rolls.Count; i++)
                remaining[i] = rolls[i].LengthMm;

            var cuts = new List<(string, string, int)>();
            var missing = new List<string>();
            foreach (var strip in strips)
            {
                long required = (long)strip.LengthMm + lossPerCutMm;
                int best = -1;
                for (int i = 0; i < rolls.Count; i++)
                {
                    if (rolls[i].WidthMm != strip.WidthMm || remaining[i] < required)
                        continue;

                    if (best < 0 || remaining[i] < remaining[best] ||
                        (remaining[i] == remaining[best] &&
                         string.CompareOrdinal(rolls[i].Id, rolls[best].Id) < 0))
                        best = i;
                }

                if (best < 0)
                {
                    missing.Add(strip.Id);
                    continue;
                }

                remaining[best] -= checked((int)required);
                cuts.Add((strip.Id, rolls[best].Id, remaining[best]));
            }

            return (fit.Status, new Plan(cuts, missing));
        }

        private static void Validate(IReadOnlyList<Piece> pieces, string parameter)
        {
            if (pieces == null) throw new ArgumentNullException(parameter);
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var piece in pieces)
            {
                if (string.IsNullOrWhiteSpace(piece.Id) || piece.Id != piece.Id.Trim() ||
                    !ids.Add(piece.Id))
                    throw new ArgumentException("Expected a nonblank, trimmed, unique ID.", parameter);
                if (piece.WidthMm <= 0 || piece.LengthMm <= 0)
                    throw new ArgumentOutOfRangeException(parameter, "Dimensions must be positive.");
            }
        }
    }
}
