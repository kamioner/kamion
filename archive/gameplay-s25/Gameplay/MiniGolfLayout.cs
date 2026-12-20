using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class MiniGolfLayout
    {
        public readonly struct Panel
        {
            public readonly string Id;
            public readonly int Degrees;

            public Panel(string id, int degrees)
            {
                Id = id;
                Degrees = degrees;
            }
        }

        public enum Outcome { InvalidData, Match, WrongId, WrongOrientation, Missing, Extra }

        // Zero-based mismatch index. A null panel at a mismatch means end of that sequence.
        public readonly struct Inspection
        {
            public readonly Outcome Status;
            public readonly int? Index;
            public readonly Panel? Expected;
            public readonly Panel? Actual;

            internal Inspection(Outcome status, int? index = null, Panel? expected = null, Panel? actual = null)
            {
                Status = status;
                Index = index;
                Expected = expected;
                Actual = actual;
            }
        }

        public static (CargoFit.Verdict Verdict, Inspection? Result) Check(
            CargoFit.Feature? declared, IReadOnlyList<Panel> plan, IReadOnlyList<Panel> received)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (fit.Status, null);

            // Validate both complete inventories before reporting any assembly mismatch.
            if (plan == null || plan.Count == 0 || received == null || !Valid(plan) || !Valid(received))
                return (fit.Status, new Inspection(Outcome.InvalidData));

            int common = Math.Min(plan.Count, received.Count);
            for (int i = 0; i < common; i++)
            {
                Panel expected = plan[i];
                Panel actual = received[i];
                if (!string.Equals(expected.Id, actual.Id, StringComparison.Ordinal))
                    return (fit.Status, new Inspection(Outcome.WrongId, i, expected, actual));
                if (expected.Degrees != actual.Degrees)
                    return (fit.Status, new Inspection(Outcome.WrongOrientation, i, expected, actual));
            }

            if (plan.Count > common)
                return (fit.Status, new Inspection(Outcome.Missing, common, plan[common]));
            if (received.Count > common)
                return (fit.Status, new Inspection(Outcome.Extra, common, null, received[common]));
            return (fit.Status, new Inspection(Outcome.Match));
        }

        private static bool Valid(IReadOnlyList<Panel> panels)
        {
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (Panel panel in panels)
            {
                if (string.IsNullOrWhiteSpace(panel.Id) || panel.Id != panel.Id.Trim() ||
                    panel.Degrees < 0 || panel.Degrees >= 360 || !ids.Add(panel.Id))
                    return false;
            }
            return true;
        }
    }
}
