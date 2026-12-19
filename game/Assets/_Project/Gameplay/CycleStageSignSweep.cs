using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class CycleStageSignSweep
    {
        public enum Outcome { Collected, ForeignId, WrongPoint, Repeat }

        public sealed class Plan
        {
            // One outcome per input scan, including ties in simulation time.
            public IReadOnlyList<Outcome> Outcomes { get; }
            public IReadOnlyList<string> MissingIds { get; }
            public bool Complete => MissingIds.Count == 0;

            internal Plan(Outcome[] outcomes, List<string> missing)
            {
                Outcomes = Array.AsReadOnly(outcomes);
                MissingIds = missing.AsReadOnly();
            }
        }

        // Invalid scenario data raises ArgumentException. A blocked vehicle has no plan.
        public static (CargoFit.Verdict Status, Plan Plan) Evaluate(
            CargoFit.Feature? declared,
            IReadOnlyList<(string SignId, string PointId)> placements,
            IReadOnlyList<(long Minute, string SignId, string PointId)> scans)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible) return (fit.Status, null);

            if (placements == null) throw new ArgumentNullException(nameof(placements));
            if (scans == null) throw new ArgumentNullException(nameof(scans));

            var expected = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (var (sign, point) in placements)
            {
                ValidateIds(sign, point, nameof(placements));
                if (!expected.TryAdd(sign, point))
                    throw new ArgumentException("Duplicate sign ID.", nameof(placements));
            }

            var collected = new HashSet<string>(StringComparer.Ordinal);
            var outcomes = new Outcome[scans.Count];
            long previous = 0;
            for (int i = 0; i < outcomes.Length; i++)
            {
                var (minute, sign, point) = scans[i];
                ValidateIds(sign, point, nameof(scans));
                if (minute < previous)
                    throw new ArgumentException("Minutes must be nonnegative and nondecreasing.", nameof(scans));
                previous = minute;

                if (!expected.TryGetValue(sign, out string requiredPoint))
                    outcomes[i] = Outcome.ForeignId;
                else if (collected.Contains(sign))
                    outcomes[i] = Outcome.Repeat;
                else if (point != requiredPoint)
                    outcomes[i] = Outcome.WrongPoint;
                else
                {
                    collected.Add(sign);
                    outcomes[i] = Outcome.Collected;
                }
            }

            var missing = new List<string>();
            foreach (string sign in expected.Keys)
                if (!collected.Contains(sign)) missing.Add(sign);
            missing.Sort(StringComparer.Ordinal);
            return (fit.Status, new Plan(outcomes, missing));
        }

        private static void ValidateIds(string sign, string point, string parameter)
        {
            if (string.IsNullOrWhiteSpace(sign) || string.IsNullOrWhiteSpace(point))
                throw new ArgumentException("Sign and point IDs are required.", parameter);
        }
    }
}
