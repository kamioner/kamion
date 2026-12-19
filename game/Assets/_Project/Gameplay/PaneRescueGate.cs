using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class PaneRescueGate
    {
        public readonly struct Gate
        {
            public readonly string Id;
            public readonly int? WidthMm;
            public readonly int? HeightMm;

            public Gate(string id, int? widthMm, int? heightMm)
            {
                Id = id;
                WidthMm = widthMm;
                HeightMm = heightMm;
            }
        }

        public enum Status { InvalidData, Clear, Blocked, MissingMeasurement }

        public readonly struct Result
        {
            public readonly Status Status;
            public readonly string GateId;
            // Null means the dimension was not measured or no calculation was possible.
            public readonly int? WidthShortfallMm;
            public readonly int? HeightShortfallMm;

            internal Result(Status status, string gateId = null, int? width = null, int? height = null)
            {
                Status = status;
                GateId = gateId;
                WidthShortfallMm = width;
                HeightShortfallMm = height;
            }
        }

        public static (CargoFit.Verdict Fit, Result? Operation) Check(
            CargoFit.Feature? declared, int widthWithMirrorsMm, int loadedHeightMm,
            int sideMarginMm, int topMarginMm, IReadOnlyList<Gate> route)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return (fit, null);

            long width = widthWithMirrorsMm + 2L * sideMarginMm;
            long height = (long)loadedHeightMm + topMarginMm;
            if (widthWithMirrorsMm <= 0 || loadedHeightMm <= 0 ||
                sideMarginMm < 0 || topMarginMm < 0 ||
                width > int.MaxValue || height > int.MaxValue || route == null)
                return (fit, new Result(Status.InvalidData));

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var first = new Result(Status.Clear, null, 0, 0);
            foreach (var gate in route)
            {
                if (string.IsNullOrWhiteSpace(gate.Id) || gate.Id != gate.Id.Trim() ||
                    !ids.Add(gate.Id) || gate.WidthMm <= 0 || gate.HeightMm <= 0)
                    return (fit, new Result(Status.InvalidData));

                // Validate the entire route even after the first obstacle.
                if (first.Status != Status.Clear) continue;
                int? dw = Shortfall((int)width, gate.WidthMm);
                int? dh = Shortfall((int)height, gate.HeightMm);
                if (dw > 0 || dh > 0)
                    first = new Result(Status.Blocked, gate.Id, dw, dh);
                else if (!dw.HasValue || !dh.HasValue)
                    first = new Result(Status.MissingMeasurement, gate.Id, dw, dh);
            }
            return (fit, first);
        }

        static int? Shortfall(int required, int? measured)
        {
            if (!measured.HasValue) return null;
            return Math.Max(0, required - measured.Value);
        }
    }
}
