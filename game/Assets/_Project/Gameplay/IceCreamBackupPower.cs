using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class IceCreamBackupPower
    {
        public enum Outcome { Unknown, Incompatible, InvalidInput, NoSolution, Success }

        public readonly struct Stage
        {
            public readonly string Id;
            public readonly long FromMinute, ToMinute, WhPerMinute;
            public readonly bool Powered;

            public Stage(string id, long fromMinute, long toMinute, bool powered, long whPerMinute)
            {
                Id = id;
                FromMinute = fromMinute;
                ToMinute = toMinute;
                Powered = powered;
                WhPerMinute = whPerMinute;
            }
        }

        // Ordered [from, to) stops. Gaps and empty intervals leave the reserve unchanged.
        public static (Outcome Status, long? FirstUncoveredMinute, long? FinalWh) Evaluate(
            CargoFit.Feature? declared, long capacityWh, long initialWh, IReadOnlyList<Stage> stages)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets | CargoFit.Feature.Refrigeration, declared);
            if (fit.Status == CargoFit.Verdict.Unknown) return (Outcome.Unknown, null, null);
            if (fit.Status != CargoFit.Verdict.Compatible) return (Outcome.Incompatible, null, null);

            if (stages == null || capacityWh < 0 || initialWh < 0 || initialWh > capacityWh)
                return (Outcome.InvalidInput, null, null);

            // Validate the entire plan before reporting an early shortage.
            long previousEnd = 0;
            for (int i = 0; i < stages.Count; i++)
            {
                var stage = stages[i];
                if (string.IsNullOrWhiteSpace(stage.Id) || stage.FromMinute < previousEnd ||
                    stage.ToMinute < stage.FromMinute || stage.WhPerMinute < 0)
                    return (Outcome.InvalidInput, null, null);
                previousEnd = stage.ToMinute;
            }

            long reserve = initialWh;
            for (int i = 0; i < stages.Count; i++)
            {
                var stage = stages[i];
                long rate = stage.WhPerMinute;
                if (rate == 0) continue;
                long minutes = stage.ToMinute - stage.FromMinute;

                // Bound each product by the available space or energy before multiplying.
                if (stage.Powered)
                    reserve = minutes > (capacityWh - reserve) / rate
                        ? capacityWh : reserve + minutes * rate;
                else
                {
                    long covered = reserve / rate;
                    if (minutes > covered)
                        return (Outcome.NoSolution, stage.FromMinute + covered, null);
                    reserve -= minutes * rate;
                }
            }
            return (Outcome.Success, null, reserve);
        }
    }
}
