using System.Collections.Generic;
using static Game.Gameplay.CargoFit;

namespace Game.Gameplay
{
    public static class TrailerSwapImpact
    {
        // Preserve offer order within each group. Omit unchanged known verdicts.
        public static (IReadOnlyList<string> Gained, IReadOnlyList<string> Lost,
            IReadOnlyList<string> Unknown) Compare(
            IReadOnlyList<(string Id, Feature? Required)> offers, Feature? before, Feature? after)
        {
            var gained = new List<string>();
            var lost = new List<string>();
            var unknown = new List<string>();

            foreach (var (id, required) in offers)
            {
                Verdict previous = Check(required, before).Status;
                Verdict next = Check(required, after).Status;
                if (previous == Verdict.Unknown || next == Verdict.Unknown)
                    unknown.Add(id);
                else if (previous != next)
                {
                    if (next == Verdict.Compatible) gained.Add(id);
                    else lost.Add(id);
                }
            }

            return (gained, lost, unknown);
        }
    }
}
