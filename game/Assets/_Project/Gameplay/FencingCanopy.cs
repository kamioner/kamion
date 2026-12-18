using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class FencingCanopy
    {
        public enum Status { InvalidData, Clear, TooLow, UnknownClearance }

        public readonly struct Result
        {
            public readonly Status State;
            public readonly int? RequiredMm;
            public readonly string BeamId;
            public readonly int? MissingMm;

            internal Result(Status state, int requiredMm, string beamId, int? missingMm)
            {
                State = state;
                RequiredMm = requiredMm;
                BeamId = beamId;
                MissingMm = missingMm;
            }
        }

        // A missing assessment is reserved for CargoFit refusals.
        public static (CargoFit.Verdict Fit, Result? Assessment) Check(
            CargoFit.Feature? declared, int platformMm, int marginMm,
            IReadOnlyList<(string Id, int HeightMm)> pallets,
            IReadOnlyList<(string Id, int? ClearanceMm)> route)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return (fit, null);

            if (platformMm <= 0 || marginMm < 0 || pallets == null || pallets.Count == 0 ||
                route == null || route.Count == 0)
                return (fit, default(Result));

            var ids = new HashSet<string>(StringComparer.Ordinal);
            int tallest = 0;
            foreach (var pallet in pallets)
            {
                if (string.IsNullOrWhiteSpace(pallet.Id) || !ids.Add(pallet.Id) || pallet.HeightMm <= 0)
                    return (fit, default(Result));
                tallest = Math.Max(tallest, pallet.HeightMm);
            }

            long sum = (long)platformMm + tallest + marginMm;
            if (sum > int.MaxValue)
                return (fit, default(Result));

            // Validate all definitions before evaluating the first obstruction in route order.
            ids.Clear();
            foreach (var beam in route)
                if (string.IsNullOrWhiteSpace(beam.Id) || !ids.Add(beam.Id) || beam.ClearanceMm <= 0)
                    return (fit, default(Result));

            int requiredMm = (int)sum;
            foreach (var beam in route)
            {
                if (!beam.ClearanceMm.HasValue)
                    return (fit, new Result(Status.UnknownClearance, requiredMm, beam.Id, null));
                if (beam.ClearanceMm.Value < requiredMm)
                    return (fit, new Result(Status.TooLow, requiredMm, beam.Id, requiredMm - beam.ClearanceMm.Value));
            }
            return (fit, new Result(Status.Clear, requiredMm, null, 0));
        }
    }
}
