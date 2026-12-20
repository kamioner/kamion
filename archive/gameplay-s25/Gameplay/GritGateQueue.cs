using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class GritGateQueue
    {
        public enum Outcome { Unknown, Incompatible, InvalidInput, NoSolution, Planned }

        public readonly struct Gate
        {
            public readonly string Id;
            public readonly long OpenMinute, CloseMinute, RemainingMinutes, PlayerMinutes;
            public readonly IReadOnlyList<long> AheadMinutes;
            public readonly bool PermanentlyDisabled;

            public Gate(string id, long openMinute, long closeMinute, long remainingMinutes,
                IReadOnlyList<long> aheadMinutes, long playerMinutes, bool permanentlyDisabled = false)
            {
                Id = id;
                OpenMinute = openMinute;
                CloseMinute = closeMinute;
                RemainingMinutes = remainingMinutes;
                AheadMinutes = aheadMinutes;
                PlayerMinutes = playerMinutes;
                PermanentlyDisabled = permanentlyDisabled;
            }
        }

        // Times are simulation minutes. Only Planned carries a gate and times.
        public static (Outcome Status, string GateId, long? WaitMinutes, long? FinishMinute)
            Choose(CargoFit.Feature? declared, long nowMinute, IReadOnlyList<Gate> gates)
        {
            var fit = CargoFit.Check(CargoFit.Feature.LooseBulk, declared);
            if (fit.Status == CargoFit.Verdict.Unknown)
                return (Outcome.Unknown, null, null, null);
            if (fit.Status == CargoFit.Verdict.Incompatible)
                return (Outcome.Incompatible, null, null, null);

            var invalid = (Outcome.InvalidInput, (string)null, (long?)null, (long?)null);
            if (nowMinute < 0 || gates == null) return invalid;

            var ids = new HashSet<string>(StringComparer.Ordinal);
            string bestId = null;
            long bestWait = 0, bestFinish = 0;
            foreach (var gate in gates)
            {
                if (gate.PermanentlyDisabled) continue;
                if (string.IsNullOrWhiteSpace(gate.Id) || gate.Id.Trim() != gate.Id ||
                    !ids.Add(gate.Id) || gate.OpenMinute < 0 || gate.CloseMinute <= gate.OpenMinute ||
                    gate.RemainingMinutes < 0 || gate.PlayerMinutes <= 0 || gate.AheadMinutes == null)
                    return invalid;

                // Work resumes at opening. The player's wait includes any time until then.
                long start = Math.Max(nowMinute, gate.OpenMinute);
                if (gate.RemainingMinutes > long.MaxValue - start) return invalid;
                start += gate.RemainingMinutes;
                foreach (long duration in gate.AheadMinutes)
                {
                    if (duration <= 0 || duration > long.MaxValue - start) return invalid;
                    start += duration;
                }

                if (gate.PlayerMinutes > long.MaxValue - start) return invalid;
                long finish = start + gate.PlayerMinutes;
                if (finish > gate.CloseMinute) continue;
                if (bestId == null || finish < bestFinish ||
                    (finish == bestFinish && string.CompareOrdinal(gate.Id, bestId) < 0))
                {
                    bestId = gate.Id;
                    bestWait = start - nowMinute;
                    bestFinish = finish;
                }
            }

            if (bestId == null) return (Outcome.NoSolution, null, null, null);
            return (Outcome.Planned, bestId, bestWait, bestFinish);
        }
    }
}
