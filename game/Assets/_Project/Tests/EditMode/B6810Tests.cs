using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.BerryCoolingCost;
using Feature = Game.Gameplay.CargoFit.Feature;
using Verdict = Game.Gameplay.CargoFit.Verdict;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: fictional mode rates, times and prices.
    public class B6810Tests
    {
        private const Feature Both = Feature.Refrigeration | Feature.Pallets;
        private static readonly Mode[] Modes = { new Mode("cold", 1000), new Mode("off", 0), new Mode("Cold", 500) };

        [Test]
        public void AcrossMidnightWithOffStopAndGap()
        {
            var trip = new[] { new Segment("c", "Cold", 1500, 1530),
                new Segment("a", "cold", 1410, 1440), new Segment("b", "off", 1440, 1490) };
            var result = Calculate(Both, 650, Modes, trip);
            Assert.AreEqual(Verdict.Compatible, result.Fit);
            Assert.AreEqual(0, result.Missing.Count);
            Assert.AreEqual(Error.None, result.Failure);
            Assert.AreEqual(488L, result.CostGrosze);
            Assert.AreEqual(result.CostGrosze, Calculate(Both, 650, Modes, trip).CostGrosze);
            Assert.AreEqual("c", trip[0].Id);
            Assert.AreEqual("cold", Modes[0].Id);
        }

        [Test]
        public void SplitPreservesFractionalMillilitres()
        {
            var rates = new[] { new Mode("x", 30) };
            var whole = Calculate(Both, 600, rates, new[] { new Segment("a", "x", 0, 2) });
            var split = Calculate(Both, 600, rates, new[] {
                new Segment("a", "x", 0, 1), new Segment("A", "x", 1, 2) });
            Assert.AreEqual(1L, whole.CostGrosze);
            Assert.AreEqual(whole.CostGrosze, split.CostGrosze);
        }

        private static Result Minute(long rate, long price) =>
            Calculate(Both, price, new[] { new Mode("x", rate) }, new[] { new Segment("s", "x", 0, 1) });

        [Test]
        public void RoundHalfUp()
        {
            Assert.AreEqual(0L, Minute(29999, 1).CostGrosze);
            Assert.AreEqual(1L, Minute(30000, 1).CostGrosze);
            Assert.AreEqual(1L, Minute(30001, 1).CostGrosze);
        }

        [Test]
        public void ZeroUsage()
        {
            Assert.AreEqual(0L, Calculate(Both, 650, Modes, new Segment[0]).CostGrosze);
            Assert.AreEqual(0L, Calculate(Both, 650, Modes,
                new[] { new Segment("s", "off", 0, long.MaxValue) }).CostGrosze);
        }

        [Test]
        public void LargeProductsAndOverflow()
        {
            Assert.AreEqual(long.MaxValue, Minute(long.MaxValue, 60000).CostGrosze);
            var overflow = Minute(long.MaxValue, long.MaxValue);
            Assert.AreEqual(Error.Overflow, overflow.Failure);
            Assert.AreEqual(null, overflow.CostGrosze);
        }

        private static void Invalid(Result result)
        {
            Assert.AreEqual(Error.InvalidData, result.Failure);
            Assert.AreEqual(null, result.CostGrosze);
        }

        [Test]
        public void RejectInvalidSettings()
        {
            Invalid(Minute(1, 0));
            Invalid(Minute(1, -1));
            Invalid(Minute(-1, 1));
            Invalid(Calculate(Both, 1, null, new Segment[0]));
            Invalid(Calculate(Both, 1, Modes, null));
            Invalid(Calculate(Both, 1, new Mode[0], new Segment[0]));
            Invalid(Calculate(Both, 1, new[] { Modes[0], Modes[0] }, new Segment[0]));
            Invalid(Calculate(Both, 1, new[] { new Mode(" ", 0) }, new Segment[0]));
        }

        private static void Reject(params Segment[] trip) => Invalid(Calculate(Both, 650, Modes, trip));

        [Test]
        public void RejectUnknownModeAndInvalidIds()
        {
            Reject(new Segment("s", "COLD", 0, 1));
            Reject(new Segment("s", null, 0, 1));
            Reject(new Segment(null, "cold", 0, 1));
            Reject(new Segment(" a", "cold", 0, 1));
            Reject(new Segment("a", "cold", 0, 1), new Segment("a", "off", 1, 2));
        }

        [Test]
        public void RejectInvalidIntervals()
        {
            Reject(new Segment("s", "cold", -1, 1));
            Reject(new Segment("s", "cold", 1, 1));
            Reject(new Segment("s", "cold", 2, 1));
            Reject(new Segment("b", "off", 1, 3), new Segment("a", "cold", 0, 2));
            Reject(new Segment("b", "off", 0, 1), new Segment("a", "cold", 0, 2));
        }

        private static void Blocked(Feature? declared, Verdict expected, params Feature[] missing)
        {
            var result = Calculate(declared, 0, null, null);
            Assert.AreEqual(expected, result.Fit);
            Assert.AreEqual(Error.None, result.Failure);
            Assert.AreEqual(null, result.CostGrosze);
            Assert.AreEqual(missing.Length, result.Missing.Count);
            for (int i = 0; i < missing.Length; i++)
                Assert.AreEqual(missing[i], result.Missing[i]);
        }

        [Test]
        public void UnknownDeclaration()
        {
            Blocked(null, Verdict.Unknown);
            Blocked((Feature)8, Verdict.Unknown);
        }

        [Test]
        public void MissingPallets() => Blocked(Feature.Refrigeration, Verdict.Incompatible, Feature.Pallets);

        [Test]
        public void MissingCooling() => Blocked(Feature.Pallets, Verdict.Incompatible, Feature.Refrigeration);

        [Test]
        public void MissingBoth() => Blocked(Feature.None, Verdict.Incompatible, Feature.Pallets, Feature.Refrigeration);
    }
}
