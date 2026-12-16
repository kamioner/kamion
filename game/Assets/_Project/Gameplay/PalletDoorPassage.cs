using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class PalletDoorPassage
    {
        public enum Passage { Straight, Rotated90, TooTall, TooWide, RotationForbidden }

        public readonly struct Piece
        {
            public readonly string Id;
            // Width along x (right), depth along y (inward) from the rear left corner.
            public readonly int WidthMm, DepthMm, HeightMm;
            public readonly bool CanRotate;

            public Piece(string id, int widthMm, int depthMm, int heightMm, bool canRotate)
            {
                Id = id;
                WidthMm = widthMm;
                DepthMm = depthMm;
                HeightMm = heightMm;
                CanRotate = canRotate;
            }
        }

        public static (CargoFit.Verdict Status, IReadOnlyList<(string Id, Passage Result)> Pieces) Check(
            CargoFit.Feature? declared, IReadOnlyList<Piece> pieces, int widthMm, int heightMm,
            int leftMm, int rightMm, int bottomMm, int topMm)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (status != CargoFit.Verdict.Compatible)
                return (status, Array.Empty<(string, Passage)>());

            if (pieces == null) throw new ArgumentNullException(nameof(pieces));
            long width = (long)widthMm - leftMm - rightMm;
            long height = (long)heightMm - bottomMm - topMm;
            if (leftMm < 0 || rightMm < 0 || bottomMm < 0 || topMm < 0 ||
                width <= 0 || height <= 0)
                throw new ArgumentException("Clearances must be nonnegative and leave a positive opening.");

            var results = new (string Id, Passage Result)[pieces.Count];
            var ids = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < results.Length; i++)
            {
                Piece piece = pieces[i];
                if (string.IsNullOrWhiteSpace(piece.Id) || !ids.Add(piece.Id) ||
                    piece.WidthMm <= 0 || piece.DepthMm <= 0 || piece.HeightMm <= 0)
                    throw new ArgumentException($"Invalid dimensions or missing/duplicate ID at index {i}.", nameof(pieces));

                Passage result;
                if (piece.HeightMm > height) result = Passage.TooTall;
                else if (piece.WidthMm <= width) result = Passage.Straight;
                else if (piece.DepthMm > width) result = Passage.TooWide;
                else result = piece.CanRotate ? Passage.Rotated90 : Passage.RotationForbidden;
                results[i] = (piece.Id, result);
            }
            return (status, Array.AsReadOnly(results));
        }
    }
}
