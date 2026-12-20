using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class StageFreightPass
    {
        public enum Decision
        {
            Unknown, Incompatible, InvalidData, Unassigned, Revoked, TooEarly, Expired, Active
        }

        public readonly struct Pass
        {
            public readonly string VehicleId;
            public readonly string ZoneId;
            public readonly long FromMinute;
            public readonly long UntilMinute;
            public readonly long? RevokedAtMinute;

            public Pass(string vehicleId, string zoneId, long fromMinute, long untilMinute,
                long? revokedAtMinute = null)
            {
                VehicleId = vehicleId;
                ZoneId = zoneId;
                FromMinute = fromMinute;
                UntilMinute = untilMinute;
                RevokedAtMinute = revokedAtMinute;
            }
        }

        public static Decision Check(CargoFit.Feature? declared, string vehicleId, string zoneId,
            long entryMinute, IReadOnlyList<Pass> passes)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status == CargoFit.Verdict.Unknown) return Decision.Unknown;
            if (fit.Status == CargoFit.Verdict.Incompatible) return Decision.Incompatible;

            if (string.IsNullOrWhiteSpace(vehicleId) || string.IsNullOrWhiteSpace(zoneId) ||
                entryMinute < 0 || passes == null)
                return Decision.InvalidData;

            // ValueTuple compares string IDs ordinally. Validate even rows after a match.
            var seen = new HashSet<(string, string)>();
            Pass? match = null;
            foreach (var pass in passes)
            {
                if (string.IsNullOrWhiteSpace(pass.VehicleId) || string.IsNullOrWhiteSpace(pass.ZoneId) ||
                    pass.FromMinute < 0 || pass.UntilMinute <= pass.FromMinute ||
                    pass.RevokedAtMinute < 0 || !seen.Add((pass.VehicleId, pass.ZoneId)))
                    return Decision.InvalidData;

                if (pass.VehicleId == vehicleId && pass.ZoneId == zoneId)
                    match = pass;
            }

            if (!match.HasValue) return Decision.Unassigned;
            var assigned = match.Value;
            // An effective revocation takes precedence even at the validity boundaries.
            if (assigned.RevokedAtMinute <= entryMinute) return Decision.Revoked;
            if (entryMinute < assigned.FromMinute) return Decision.TooEarly;
            if (entryMinute >= assigned.UntilMinute) return Decision.Expired;
            return Decision.Active;
        }
    }
}
