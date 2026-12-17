using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class PickupEntrance
    {
        public enum Status { Unknown, Incompatible, InvalidInput, NoEntrance, Selected }

        // Each margin is the total extra clearance required on that axis.
        public struct Rig
        {
            public int? HeightMm, WidthMm, HeightMarginMm, WidthMarginMm;
        }

        public struct Gate
        {
            public string Id;
            public int? ClearanceMm, WidthMm, DistanceToRampM;
            // Absolute simulation minutes, [OpenFrom, OpenUntil).
            public long? OpenFrom, OpenUntil;
        }

        public static (Status Status, string GateId, int? DistanceToRampM) Plan(
            CargoFit.Feature? declared, Rig rig, long? arrivalMinute, IReadOnlyList<Gate> gates)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status == CargoFit.Verdict.Unknown)
                return (Status.Unknown, null, null);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (Status.Incompatible, null, null);

            if (arrivalMinute < 0 || rig.HeightMm <= 0 || rig.WidthMm <= 0 ||
                rig.HeightMarginMm < 0 || rig.WidthMarginMm < 0)
                return (Status.InvalidInput, null, null);

            long? height = (long?)rig.HeightMm + rig.HeightMarginMm;
            long? width = (long?)rig.WidthMm + rig.WidthMarginMm;
            if (height > int.MaxValue || width > int.MaxValue)
                return (Status.InvalidInput, null, null);
            if (gates == null || arrivalMinute == null || height == null || width == null)
                return (Status.Unknown, null, null);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            Gate best = default;
            bool incomplete = false;
            foreach (var gate in gates)
            {
                if (gate.Id != null && (string.IsNullOrWhiteSpace(gate.Id) || !ids.Add(gate.Id)) ||
                    gate.OpenFrom < 0 || gate.OpenUntil < 0 || gate.OpenFrom >= gate.OpenUntil ||
                    gate.ClearanceMm <= 0 || gate.WidthMm <= 0 || gate.DistanceToRampM < 0)
                    return (Status.InvalidInput, null, null);

                if (arrivalMinute < gate.OpenFrom || arrivalMinute >= gate.OpenUntil ||
                    gate.ClearanceMm < height || gate.WidthMm < width)
                    continue;

                // An unresolved candidate could change the winner.
                if (gate.Id == null || gate.OpenFrom == null || gate.OpenUntil == null ||
                    gate.ClearanceMm == null || gate.WidthMm == null || gate.DistanceToRampM == null)
                {
                    incomplete = true;
                    continue;
                }

                if (best.Id == null || gate.DistanceToRampM < best.DistanceToRampM ||
                    (gate.DistanceToRampM == best.DistanceToRampM && string.CompareOrdinal(gate.Id, best.Id) < 0))
                    best = gate;
            }

            if (incomplete)
                return (Status.Unknown, null, null);
            if (best.Id == null)
                return (Status.NoEntrance, null, null);
            return (Status.Selected, best.Id, best.DistanceToRampM);
        }
    }
}
