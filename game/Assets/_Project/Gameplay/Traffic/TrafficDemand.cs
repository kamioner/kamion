using System;

namespace Game.Gameplay.Traffic
{
    // One instance per active inbound lane. The scenario owns the game clock.
    public sealed class TrafficDemand
    {
        public enum Area { City, Village, S8 }
        public enum Phase { Night, OffPeak, MorningPeak, AfternoonPeak }

        readonly Area area;
        // Keep vehicle-seconds until a whole attempt is due. Negative = prepaid by scheduled runs.
        decimal balance;
        public long Attempts { get; private set; }
        public long Refused { get; private set; }

        public TrafficDemand(Area area)
        {
            this.area = area;
            Rate(Phase.Night);
        }

        // WORKING_VALUE, docs/design/RUCH-AI.md, vehicles per game hour.
        int Rate(Phase phase)
        {
            var (night, day, peak) = area switch
            {
                Area.City => (30, 180, 360),
                Area.Village => (5, 40, 80),
                Area.S8 => (90, 300, 480),
                _ => throw new ArgumentOutOfRangeException(nameof(area))
            };
            return phase switch
            {
                Phase.Night => night,
                Phase.OffPeak => day,
                Phase.MorningPeak or Phase.AfternoonPeak => peak,
                _ => throw new ArgumentOutOfRangeException(nameof(phase))
            };
        }

        // blend is the mean transition fraction over this step. Count scheduled departures once,
        // never intermediate stops. Each due attempt gets a fresh gap check, even in a long step.
        public int Step(double gameSeconds, Phase phase, Func<bool> trySpawn,
            int scheduledDepartures = 0, Phase? next = null, double blend = 0)
        {
            if (!(gameSeconds >= 0 && gameSeconds <= double.MaxValue))
                throw new ArgumentOutOfRangeException(nameof(gameSeconds));
            if (!(blend >= 0 && blend <= 1))
                throw new ArgumentOutOfRangeException(nameof(blend));
            if (scheduledDepartures < 0)
                throw new ArgumentOutOfRangeException(nameof(scheduledDepartures));
            if (trySpawn == null) throw new ArgumentNullException(nameof(trySpawn));
            if (gameSeconds == 0) return 0;

            int start = Rate(phase);
            decimal rate = start + (Rate(next ?? phase) - start) * (decimal)blend;
            const decimal hour = 3600m;
            decimal total = balance + rate * (decimal)gameSeconds - scheduledDepartures * hour;
            int due = total > 0 ? (int)(total / hour) : 0;
            balance = total - due * hour;
            for (int i = 0; i < due; i++)
            {
                Attempts++;
                if (!trySpawn()) Refused++;
            }
            return due;
        }
    }
}
