using System;

namespace Game.Gameplay
{
    public sealed class GateWaypoint
    {
        public readonly string RegionId;
        public readonly string CompanyId;
        public readonly string GateId;
        public readonly (double East, double North, double Height) GlobalPosition;

        GateWaypoint(CompanyDirectory.Gate gate)
        {
            RegionId = gate.RegionId;
            CompanyId = gate.CompanyId;
            GateId = gate.GateId;
            GlobalPosition = gate.GlobalPosition;
        }

        public static bool TryCreate(CompanyDirectory directory, string regionId, string companyId,
            string gateId, out GateWaypoint waypoint)
        {
            if (directory == null) throw new ArgumentNullException(nameof(directory));
            if (!directory.TryGetGate(regionId, companyId, gateId, out var gate))
            {
                waypoint = null;
                return false;
            }

            waypoint = new GateWaypoint(gate);
            return true;
        }
    }
}
