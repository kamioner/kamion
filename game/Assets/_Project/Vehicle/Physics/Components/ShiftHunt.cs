using System.Collections.Generic;

namespace Game.Vehicle.Physics
{
    /// <summary>Offline analysis of ordered, engaged gear samples. Include unchanged gears
    /// so that changes in driver demand between shifts break the sequence.</summary>
    public static class ShiftHunt
    {
        public readonly struct Sample
        {
            public readonly int Gear;
            public readonly bool Manual;
            public readonly double Demand; // Driver pedal before torque cuts.

            public Sample(int gear, bool manual, double demand)
            {
                Gear = gear;
                Manual = manual;
                Demand = demand;
            }
        }

        public static IEnumerable<(int EndIndex, int From, int Up, int Down, int To)> Find(IReadOnlyList<Sample> trace)
        {
            int a = -1, b = -1, c = -1;
            for (int i = 0; i < trace.Count; i++)
            {
                Sample current = trace[i];
                if (current.Manual || current.Gear <= 0)
                {
                    a = b = c = -1;
                    continue;
                }

                if (c < 0 || current.Demand != trace[c].Demand)
                {
                    a = b = -1;
                    c = i;
                    continue;
                }

                if (current.Gear == trace[c].Gear)
                    continue;

                if (a >= 0 && trace[a].Gear < trace[b].Gear &&
                    trace[b].Gear > trace[c].Gear && trace[c].Gear < current.Gear)
                    yield return (i, trace[a].Gear, trace[b].Gear, trace[c].Gear, current.Gear);

                a = b;
                b = c;
                c = i;
            }
        }
    }
}
