using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class ClockDialHands
    {
        public enum Role { Hour, Minute }
        public enum Outcome { InvalidData, NoPair, Selected }

        public readonly struct Requirement
        {
            public readonly string MountId;
            public readonly int LengthMm, ToleranceMm;

            public Requirement(string mountId, int lengthMm, int toleranceMm)
            {
                MountId = mountId;
                LengthMm = lengthMm;
                ToleranceMm = toleranceMm;
            }

            internal bool Valid => !string.IsNullOrWhiteSpace(MountId)
                && LengthMm > 0 && ToleranceMm >= 0;
        }

        public readonly struct Hand
        {
            public readonly string Id, MountId;
            public readonly Role Kind;
            public readonly int LengthMm, MassG;

            public Hand(string id, Role kind, string mountId, int lengthMm, int massG)
            {
                Id = id;
                Kind = kind;
                MountId = mountId;
                LengthMm = lengthMm;
                MassG = massG;
            }
        }

        public readonly struct Pair
        {
            public readonly Hand Hour, Minute;
            public readonly long TotalDeviationMm;
            public long TotalMassG => (long)Hour.MassG + Minute.MassG;

            internal Pair(Hand hour, Hand minute, long totalDeviationMm)
            {
                Hour = hour;
                Minute = minute;
                TotalDeviationMm = totalDeviationMm;
            }
        }

        public static (CargoFit.Verdict Fit, Outcome? Status, Pair? Selection) Select(
            CargoFit.Feature? declared, Requirement hour, Requirement minute, IReadOnlyList<Hand> hands)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible) return (fit, null, null);
            if (!hour.Valid || !minute.Valid || hands == null)
                return (fit, Outcome.InvalidData, null);

            // Roles are disjoint and both scores additive, so each minimum is independent.
            var ids = new HashSet<string>(StringComparer.Ordinal);
            Hand? bestHour = null, bestMinute = null;
            foreach (var hand in hands)
            {
                if (string.IsNullOrWhiteSpace(hand.Id) || !ids.Add(hand.Id)
                    || string.IsNullOrWhiteSpace(hand.MountId) || hand.LengthMm <= 0 || hand.MassG <= 0
                    || (hand.Kind != Role.Hour && hand.Kind != Role.Minute))
                    return (fit, Outcome.InvalidData, null);

                if (hand.Kind == Role.Hour) Consider(hand, hour, ref bestHour);
                else Consider(hand, minute, ref bestMinute);
            }

            if (!bestHour.HasValue || !bestMinute.HasValue) return (fit, Outcome.NoPair, null);
            long deviation = (long)Deviation(bestHour.Value, hour) + Deviation(bestMinute.Value, minute);
            return (fit, Outcome.Selected, new Pair(bestHour.Value, bestMinute.Value, deviation));
        }

        // Both lengths are positive Int32 values, so their difference fits Int32.
        static int Deviation(Hand hand, Requirement target) => Math.Abs(hand.LengthMm - target.LengthMm);

        static void Consider(Hand hand, Requirement target, ref Hand? best)
        {
            if (hand.MountId != target.MountId) return;
            int delta = Deviation(hand, target);
            if (delta > target.ToleranceMm) return;
            if (best.HasValue)
            {
                var current = best.Value;
                int order = delta.CompareTo(Deviation(current, target));
                if (order == 0) order = hand.MassG.CompareTo(current.MassG);
                if (order == 0) order = string.CompareOrdinal(hand.Id, current.Id);
                if (order >= 0) return;
            }
            best = hand;
        }
    }
}
