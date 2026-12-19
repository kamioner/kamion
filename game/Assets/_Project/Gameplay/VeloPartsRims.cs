using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class VeloPartsRims
    {
        public readonly struct Rim
        {
            public readonly string Id;
            public readonly long HeightMm, PitchMm, MassG;

            public Rim(string id, long heightMm, long pitchMm, long massG)
            {
                Id = id;
                HeightMm = heightMm;
                PitchMm = pitchMm;
                MassG = massG;
            }
        }

        public readonly struct Pallet
        {
            // Tare includes both base and lid. Limits apply to the complete stack.
            public readonly long BaseMm, LidMm, TareG, MaxHeightMm, MaxMassG;

            public Pallet(long baseMm, long lidMm, long tareG, long maxHeightMm, long maxMassG)
            {
                BaseMm = baseMm;
                LidMm = lidMm;
                TareG = tareG;
                MaxHeightMm = maxHeightMm;
                MaxMassG = maxMassG;
            }
        }

        public enum Outcome { Blocked, InvalidData, Infeasible, Ready }

        public readonly struct Plan
        {
            public readonly long Capacity, PalletCount;

            internal Plan(long capacity, long palletCount)
            {
                Capacity = capacity;
                PalletCount = palletCount;
            }
        }

        public static (CargoFit.Verdict Verdict, Outcome Status, Plan? Result) Calculate(
            CargoFit.Feature? declared, IReadOnlyList<Rim> definitions, string rimId,
            long quantity, Pallet pallet)
        {
            var verdict = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (verdict != CargoFit.Verdict.Compatible)
                return (verdict, Outcome.Blocked, null);

            if (definitions == null || !ValidId(rimId) || quantity <= 0 ||
                pallet.BaseMm < 0 || pallet.LidMm < 0 || pallet.TareG < 0 ||
                pallet.MaxHeightMm <= 0 || pallet.MaxMassG <= 0)
                return (verdict, Outcome.InvalidData, null);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            Rim selected = default;
            foreach (var rim in definitions)
            {
                if (!ValidId(rim.Id) || !ids.Add(rim.Id) || rim.HeightMm <= 0 ||
                    rim.PitchMm <= 0 || rim.MassG <= 0)
                    return (verdict, Outcome.InvalidData, null);

                if (string.Equals(rim.Id, rimId, StringComparison.Ordinal))
                    selected = rim;
            }
            if (selected.Id == null)
                return (verdict, Outcome.InvalidData, null);

            // Subtract in stages so even unrepresentable gross totals are safely rejected.
            long space = pallet.MaxHeightMm - pallet.BaseMm;
            long payload = pallet.MaxMassG - pallet.TareG;
            if (space < pallet.LidMm || space - pallet.LidMm < selected.HeightMm ||
                payload < selected.MassG)
                return (verdict, Outcome.Infeasible, null);

            long remaining = space - pallet.LidMm - selected.HeightMm;
            long capacity = Math.Min(1 + remaining / selected.PitchMm, payload / selected.MassG);
            return (verdict, Outcome.Ready, new Plan(capacity, 1 + (quantity - 1) / capacity));
        }

        private static bool ValidId(string id) =>
            !string.IsNullOrWhiteSpace(id) && id == id.Trim();
    }
}
