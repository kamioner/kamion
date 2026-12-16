using System;

namespace Game.Gameplay
{
    public static class GateArrivalCheck
    {
        public enum Result { Unknown, WrongRegion, WrongCompany, WrongGate, Match }

        // TryCreate returns null for unresolved keys. Positions may differ across catalog versions.
        public static Result Compare(GateWaypoint planned, GateWaypoint reported)
        {
            if (planned == null || reported == null)
                return Result.Unknown;
            if (!string.Equals(planned.RegionId, reported.RegionId, StringComparison.Ordinal))
                return Result.WrongRegion;
            if (!string.Equals(planned.CompanyId, reported.CompanyId, StringComparison.Ordinal))
                return Result.WrongCompany;
            if (!string.Equals(planned.GateId, reported.GateId, StringComparison.Ordinal))
                return Result.WrongGate;
            return Result.Match;
        }
    }
}
