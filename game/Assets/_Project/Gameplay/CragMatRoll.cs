using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class CragMatRoll
    {
        public readonly struct Cut
        {
            public readonly string Id;
            public readonly long LengthMm;

            public Cut(string id, long lengthMm)
            {
                Id = id;
                LengthMm = lengthMm;
            }
        }

        public enum Outcome { Blocked, InvalidData, Infeasible, Planned }

        public sealed class Plan
        {
            public IReadOnlyList<long> RemainingMm { get; }
            public int RollCount => RemainingMm.Count;

            internal Plan(List<long> remaining) => RemainingMm = remaining.AsReadOnly();
        }

        public static (CargoFit.Verdict Verdict, Outcome Status, Plan Plan) Calculate(
            CargoFit.Feature? declared, long rollMm, long allowancePerEndMm, IReadOnlyList<Cut> cuts)
        {
            var verdict = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (verdict != CargoFit.Verdict.Compatible)
                return (verdict, Outcome.Blocked, null);
            if (rollMm <= 0 || allowancePerEndMm < 0 || cuts == null)
                return (verdict, Outcome.InvalidData, null);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var remaining = new List<long>();
            bool infeasible = false;
            foreach (var cut in cuts)
            {
                if (string.IsNullOrWhiteSpace(cut.Id) || !ids.Add(cut.Id) || cut.LengthMm <= 0)
                    return (verdict, Outcome.InvalidData, null);

                // Check both ends before doubling. Continue validating even after a failed fit.
                if (cut.LengthMm > rollMm || allowancePerEndMm > (rollMm - cut.LengthMm) / 2)
                    infeasible = true;
                if (infeasible) continue;

                long required = checked(cut.LengthMm + 2 * allowancePerEndMm);
                if (remaining.Count == 0 || remaining[remaining.Count - 1] < required)
                    remaining.Add(rollMm);
                remaining[remaining.Count - 1] -= required;
            }

            if (infeasible) return (verdict, Outcome.Infeasible, null);
            return (verdict, Outcome.Planned, new Plan(remaining));
        }
    }
}
