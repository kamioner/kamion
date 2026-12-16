using System.Collections.Generic;
using Gate = Game.Gameplay.CompanyDirectory.Gate;

namespace Game.Gameplay
{
    public static class LoopEntrance
    {
        /// <summary>Returns the first matching index in the new direction, or null for no selection.</summary>
        public static int? FindIndex(Gate selected, IReadOnlyList<Gate> allowed)
        {
            if (selected == null || allowed == null) return null;

            for (int i = 0; i < allowed.Count; i++)
            {
                var gate = allowed[i];
                if (gate != null && gate.RegionId == selected.RegionId &&
                    gate.CompanyId == selected.CompanyId && gate.GateId == selected.GateId)
                    return i;
            }
            return null;
        }
    }
}
