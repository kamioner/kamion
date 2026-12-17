using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class BulkRouteCap
    {
        public enum Status { Unknown, Incompatible, InvalidInput, WithinLimits, Exceeded }

        // Ordered visits may repeat an ID. Index is zero-based and identifies the visit.
        public readonly struct Breach
        {
            public readonly int Index;
            public readonly string Id;
            public readonly long LimitKg;
            public readonly long ExcessKg;

            internal Breach(int index, string id, long limitKg, long excessKg)
            {
                Index = index;
                Id = id;
                LimitKg = limitKg;
                ExcessKg = excessKg;
            }
        }

        // Only gross weights at segment entry count towards the peak.
        public static (Status Outcome, Breach? First, long? PeakGrossKg) Evaluate(
            CargoFit.Feature? declared, long tareKg, long initialCargoKg,
            IReadOnlyList<(string Id, long LimitKg, long CargoDeltaKg)> route)
        {
            var fit = CargoFit.Check(CargoFit.Feature.LooseBulk, declared);
            if (fit.Status == CargoFit.Verdict.Incompatible)
                return (Status.Incompatible, null, null);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (Status.Unknown, null, null);

            if (tareKg <= 0 || initialCargoKg < 0 || initialCargoKg > long.MaxValue - tareKg ||
                route == null || route.Count == 0)
                return (Status.InvalidInput, null, null);

            long cargo = initialCargoKg;
            long peak = 0;
            Breach? first = null;
            for (int i = 0; i < route.Count; i++)
            {
                var leg = route[i];
                if (string.IsNullOrWhiteSpace(leg.Id) || leg.LimitKg <= 0 ||
                    leg.CargoDeltaKg < -cargo || leg.CargoDeltaKg > long.MaxValue - tareKg - cargo)
                    return (Status.InvalidInput, null, null);

                cargo += leg.CargoDeltaKg;
                long gross = tareKg + cargo;
                peak = Math.Max(peak, gross);
                if (!first.HasValue && gross > leg.LimitKg)
                    first = new Breach(i, leg.Id, leg.LimitKg, gross - leg.LimitKg);
            }

            return (first.HasValue ? Status.Exceeded : Status.WithinLimits, first, peak);
        }
    }
}
