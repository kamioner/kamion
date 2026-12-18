using System;

namespace Game.Gameplay
{
    public static class HoneyJarPlan
    {
        public enum Outcome { Unknown, Incompatible, InvalidData, NoFill, Planned }

        [Flags]
        public enum Limit { None = 0, Honey = 1, Jars = 2, Lids = 4, Order = 8 }

        public readonly struct Plan
        {
            public readonly long Filled;
            public readonly long RemainingGrams;
            public readonly Limit Limits;

            internal Plan(long filled, long remainingGrams, Limit limits)
            {
                Filled = filled;
                RemainingGrams = remainingGrams;
                Limits = limits;
            }
        }

        // One format per order. A valid zero yield still reports stock and bottlenecks.
        public static (Outcome Status, Plan? Value) Calculate(
            CargoFit.Feature? declared, string formatId, long gramsPerJar,
            long honeyGrams, long emptyJars, long lids, long ordered)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status == CargoFit.Verdict.Incompatible)
                return (Outcome.Incompatible, null);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (Outcome.Unknown, null);

            if (string.IsNullOrWhiteSpace(formatId) || gramsPerJar <= 0 || ordered <= 0 ||
                honeyGrams < 0 || emptyJars < 0 || lids < 0)
                return (Outcome.InvalidData, null);

            long fromHoney = honeyGrams / gramsPerJar;
            long filled = Math.Min(Math.Min(fromHoney, ordered), Math.Min(emptyJars, lids));
            Limit limits = Limit.None;
            if (filled == fromHoney) limits |= Limit.Honey;
            if (filled == emptyJars) limits |= Limit.Jars;
            if (filled == lids) limits |= Limit.Lids;
            if (filled == ordered) limits |= Limit.Order;

            // Multiply only after capping by fromHoney, so consumption fits in honeyGrams.
            long remaining = checked(honeyGrams - filled * gramsPerJar);
            return (filled == 0 ? Outcome.NoFill : Outcome.Planned, new Plan(filled, remaining, limits));
        }
    }
}
