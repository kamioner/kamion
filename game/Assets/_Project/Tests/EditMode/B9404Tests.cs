using System;
using Game.Gameplay;
using NUnit.Framework;
using StackModel = Game.Gameplay.LetterpressTrayStack;
using Tray = Game.Gameplay.LetterpressTrayStack.Tray;

namespace Game.Tests.EditMode
{
    public class B9404Tests
    {
        // WORKING_VALUE: all scenario dimensions and masses.
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void ExactLimitsAllowTheStack()
        {
            var result = StackModel.Check(Pallets, 30, new[] {
                new Tray("A", 10, 100, 50), new Tray("a", 20, 50, 0) });
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Status);
            Assert.AreEqual(true, result.Plan.Fits);
            Assert.AreEqual(0L, result.Plan.HeightExcessMm);
            Assert.AreEqual(0, result.Plan.Overloads.Count);
        }

        [Test]
        public void OnlyMiddleTrayOverloadedAtExactHeight()
        {
            var plan = StackModel.Check(Pallets, 60, new[] {
                new Tray("base", 10, 500, 300), new Tray("middle", 20, 200, 99),
                new Tray("top", 30, 100, 0) }).Plan;
            Assert.AreEqual(false, plan.Fits);
            Assert.AreEqual(0L, plan.HeightExcessMm);
            Assert.AreEqual(1, plan.Overloads.Count);
            Assert.AreEqual(("middle", 1L), plan.Overloads[0]);
        }

        [Test]
        public void ReportsAllExcessesInInputOrderOnEveryCall()
        {
            var trays = new[] { new Tray("Z", 20, 10, 40), new Tray("A", 30, 50, 5),
                new Tray("B", 40, 20, 0) };
            var original = (Tray[])trays.Clone();
            for (int pass = 0; pass < 2; pass++)
            {
                var plan = StackModel.Check(Pallets, 83, trays).Plan;
                Assert.AreEqual(7L, plan.HeightExcessMm);
                Assert.AreEqual(2, plan.Overloads.Count);
                Assert.AreEqual(("Z", 30L), plan.Overloads[0]);
                Assert.AreEqual(("A", 15L), plan.Overloads[1]);
                for (int i = 0; i < trays.Length; i++)
                    Assert.AreEqual(original[i], trays[i]);
            }
        }

        [Test]
        public void CargoGatePrecedesInputValidation()
        {
            var unknown = StackModel.Check(null, 0, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Status);
            Assert.AreEqual(null, unknown.Plan);
            var incompatible = StackModel.Check(CargoFit.Feature.None, 0, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatible.Status);
            Assert.AreEqual(null, incompatible.Plan);
        }

        [Test]
        public void RejectsInvalidDefinitionsAndRanges()
        {
            var tray = new Tray("x", 1, 1, 0);
            Assert.Catch<ArgumentException>(() => StackModel.Check(Pallets, 1, null));
            Assert.Catch<ArgumentException>(() => StackModel.Check(Pallets, 0, new[] { tray }));
            Assert.Catch<ArgumentException>(() => StackModel.Check(Pallets, 1, new[] { tray, tray }));
            foreach (var bad in new[] { default(Tray), new Tray(" ", 1, 1, 0),
                new Tray("x", 0, 1, 0), new Tray("x", 1, -1, 0), new Tray("x", 1, 1, -1) })
                Assert.Catch<ArgumentException>(() => StackModel.Check(Pallets, 1, new[] { bad }));
        }

        [Test]
        public void RejectsOverflowButAcceptsExactInt64Limits()
        {
            var tray = new Tray("x", 1, 1, 0);
            var high = new Tray("h", long.MaxValue, 1, 1);
            var heavy = new Tray("m", 1, long.MaxValue, 0);
            Assert.Catch<ArgumentException>(() => StackModel.Check(Pallets, 1, new[] { high, tray }));
            Assert.Catch<ArgumentException>(() => StackModel.Check(Pallets, 1, new[] { heavy, tray }));
            var max = new Tray("max", long.MaxValue, long.MaxValue, 0);
            Assert.AreEqual(true, StackModel.Check(Pallets, long.MaxValue, new[] { max }).Plan.Fits);
        }
    }
}
