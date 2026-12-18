using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class StandGateChoice
    {
        public readonly struct Dimensions
        {
            public readonly long WidthMm, HeightMm, LengthMm;

            public Dimensions(long widthMm, long heightMm, long lengthMm)
            {
                WidthMm = widthMm;
                HeightMm = heightMm;
                LengthMm = lengthMm;
            }

            internal bool Positive => WidthMm > 0 && HeightMm > 0 && LengthMm > 0;
        }

        public readonly struct Gate
        {
            public readonly string Id;
            public readonly Dimensions Limits;
            public readonly long MaxGrossG, ApproachM;

            public Gate(string id, Dimensions limits, long maxGrossG, long approachM)
            {
                Id = id;
                Limits = limits;
                MaxGrossG = maxGrossG;
                ApproachM = approachM;
            }
        }

        [Flags]
        public enum Reason { None = 0, Width = 1, Height = 2, Length = 4, GrossMass = 8 }

        public sealed class Result
        {
            // No selected gate means the valid list had no feasible approach.
            public Gate? Selected { get; }
            public IReadOnlyList<(string Id, Reason Reasons)> Rejected { get; }

            internal Result(Gate? selected, List<(string, Reason)> rejected)
            {
                Selected = selected;
                Rejected = rejected.AsReadOnly();
            }
        }

        // Total margins apply once per axis. Invalid inputs throw only after cargo approval.
        public static (CargoFit.Verdict Status, Result Choice) Choose(
            CargoFit.Feature? declared, Dimensions vehicle, Dimensions totalMargins,
            long grossG, IReadOnlyList<Gate> gates)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible) return (fit.Status, null);

            if (gates == null) throw new ArgumentNullException(nameof(gates));
            if (!vehicle.Positive) throw new ArgumentOutOfRangeException(nameof(vehicle));
            if (grossG <= 0) throw new ArgumentOutOfRangeException(nameof(grossG));
            if (totalMargins.WidthMm < 0 || totalMargins.HeightMm < 0 || totalMargins.LengthMm < 0)
                throw new ArgumentOutOfRangeException(nameof(totalMargins));

            var required = new Dimensions(
                checked(vehicle.WidthMm + totalMargins.WidthMm),
                checked(vehicle.HeightMm + totalMargins.HeightMm),
                checked(vehicle.LengthMm + totalMargins.LengthMm));

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var rejected = new List<(string, Reason)>();
            Gate? best = null;
            foreach (var gate in gates)
            {
                if (string.IsNullOrWhiteSpace(gate.Id) || !ids.Add(gate.Id))
                    throw new ArgumentException("Missing or duplicate gate ID.", nameof(gates));
                if (!gate.Limits.Positive || gate.MaxGrossG <= 0 || gate.ApproachM < 0)
                    throw new ArgumentOutOfRangeException(nameof(gates), gate.Id, "Invalid gate limits or distance.");

                var reasons = Reason.None;
                if (required.WidthMm > gate.Limits.WidthMm) reasons |= Reason.Width;
                if (required.HeightMm > gate.Limits.HeightMm) reasons |= Reason.Height;
                if (required.LengthMm > gate.Limits.LengthMm) reasons |= Reason.Length;
                if (grossG > gate.MaxGrossG) reasons |= Reason.GrossMass;
                if (reasons != Reason.None)
                {
                    rejected.Add((gate.Id, reasons));
                    continue;
                }

                if (!best.HasValue || gate.ApproachM < best.Value.ApproachM ||
                    (gate.ApproachM == best.Value.ApproachM && string.CompareOrdinal(gate.Id, best.Value.Id) < 0))
                    best = gate;
            }
            return (fit.Status, new Result(best, rejected));
        }
    }
}
