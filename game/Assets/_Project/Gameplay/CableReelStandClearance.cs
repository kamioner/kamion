using System;

namespace Game.Gameplay
{
    public static class CableReelStandClearance
    {
        public enum Outcome { NotChecked, InvalidData, NoFit, Original, Rotated }

        public readonly struct Result
        {
            public readonly CargoFit.Verdict Verdict;
            public readonly Outcome Status;
            public readonly int OriginalWidthMm;
            public readonly int RotatedWidthMm;
            public readonly int HeightMm;

            internal Result(CargoFit.Verdict verdict, Outcome status,
                int originalWidthMm = 0, int rotatedWidthMm = 0, int heightMm = 0)
            {
                Verdict = verdict;
                Status = status;
                OriginalWidthMm = originalWidthMm;
                RotatedWidthMm = rotatedWidthMm;
                HeightMm = heightMm;
            }
        }

        // Paleta i bęben są wycentrowane. Szerokość palety mierzymy wzdłuż osi.
        public static Result Check(CargoFit.Feature? declared, string standId,
            int palletWidthMm, int palletDepthMm, int palletThicknessMm,
            int diameterMm, int reelWidthMm, int axleAbovePalletMm,
            int gateWidthMm, int gateHeightMm)
        {
            var verdict = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (verdict != CargoFit.Verdict.Compatible)
                return new Result(verdict, Outcome.NotChecked);

            if (string.IsNullOrWhiteSpace(standId) || palletWidthMm <= 0 ||
                palletDepthMm <= 0 || palletThicknessMm <= 0 || diameterMm <= 0 ||
                reelWidthMm <= 0 || gateWidthMm <= 0 || gateHeightMm <= 0)
                return new Result(verdict, Outcome.InvalidData);

            long radiusMm = (diameterMm + 1L) / 2;
            long heightMm = radiusMm + axleAbovePalletMm + palletThicknessMm;
            if (axleAbovePalletMm < radiusMm || heightMm > int.MaxValue)
                return new Result(verdict, Outcome.InvalidData);

            int original = Math.Max(palletWidthMm, reelWidthMm);
            int rotated = Math.Max(palletDepthMm, diameterMm);
            var status = Outcome.NoFit;
            if (heightMm <= gateHeightMm)
            {
                if (original <= gateWidthMm) status = Outcome.Original;
                else if (rotated <= gateWidthMm) status = Outcome.Rotated;
            }

            return new Result(verdict, status, original, rotated, (int)heightMm);
        }
    }
}
