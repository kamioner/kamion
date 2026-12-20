using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.StandRentalDays;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: sample quantities, rates and event times.
    public class B5615Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void PartialReturnsAndRepeatability()
        {
            var returns = new[] { new Return("z", 1441, 2), new Return("a", 900, 3),
                new Return("b", 1440, 1) };
            var issues = new[] { new Issue("X", 800, 8, returns), new Issue("x", 1440, 2),
                new Issue("later", 1441, 5) };
            var first = Calculate(Pallets, 1440, 125, issues);
            Assert.AreEqual(CargoFit.Verdict.Compatible, first.Status);
            Assert.AreEqual(6L, first.Result.Value.OutsideUnits);
            Assert.AreEqual(750L, first.Result.Value.CostGrosz);
            Assert.AreEqual(9L, Calculate(Pallets, 2880, 125, issues).Result.Value.OutsideUnits);
            Assert.AreEqual(first, Calculate(Pallets, 1440, 125, issues));
            Assert.AreEqual("z", returns[0].Id);
            Assert.AreEqual("x", issues[1].Id);
        }

        [Test]
        public void MidnightBoundaries()
        {
            var issues = new[] { new Issue("A", 0, 4, new Return("R", 0, 4)) };
            Assert.AreEqual(0L, Calculate(Pallets, 0, 8, issues).Result.Value.OutsideUnits);
            Assert.AreEqual(0L, Calculate(Pallets, 0, 8, Array.Empty<Issue>()).Result.Value.CostGrosz);
            var free = Calculate(Pallets, 0, 0, new[] { new Issue("A", 0, 2) });
            Assert.AreEqual(2L, free.Result.Value.OutsideUnits);
            Assert.AreEqual(0L, free.Result.Value.CostGrosz);
        }

        [Test]
        public void CargoFitPrecedesValidation()
        {
            var unknown = Calculate(null, -1, -1, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Status);
            Assert.IsNull(unknown.Result);
            var incompatible = Calculate(CargoFit.Feature.Refrigeration, -1, -1, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatible.Status);
            Assert.IsNull(incompatible.Result);
            Assert.AreEqual(CargoFit.Verdict.Unknown, Calculate((CargoFit.Feature)9, 0, 0, null).Status);
        }

        static void Invalid(params Issue[] issues)
        {
            Assert.Throws<ArgumentException>(() => Calculate(Pallets, 1440, 1, issues));
        }

        [Test]
        public void InvalidDefinitions()
        {
            Invalid(new Issue(" ", 0, 1));
            Invalid(new Issue("A", 0, 1), new Issue("A", 1, 2));
            Invalid(new Issue("A", -1, 1));
            Invalid(new Issue("A", 0, 0));
            Invalid(new Issue("A", 0, 1, null));
            Invalid(new Issue("A", 0, 1, new Return(null, 0, 1)));
            Invalid(new Issue("A", 0, 2, new Return("R", 0, 1), new Return("R", 1, 1)));
            Invalid(new Issue("A", 1, 2, new Return("R", 0, 1)));
            Invalid(new Issue("A", 0, 2, new Return("R", 0, 0)));
        }

        [Test]
        public void RejectExcessPerIssueEvenAfterCutoff()
        {
            Invalid(new Issue("A", 0, 2, new Return("R", 1, 3)), new Issue("B", 0, 5));
            Invalid(new Issue("A", 0, 2, new Return("R", 1, 1), new Return("S", 1441, 2)));
        }

        [Test]
        public void InvalidReport()
        {
            Assert.Throws<ArgumentNullException>(() => Calculate(Pallets, 0, 1, null));
            Assert.Throws<ArgumentOutOfRangeException>(() => Calculate(Pallets, -1440, 1, Array.Empty<Issue>()));
            Assert.Throws<ArgumentOutOfRangeException>(() => Calculate(Pallets, 1439, 1, Array.Empty<Issue>()));
            Assert.Throws<ArgumentOutOfRangeException>(() => Calculate(Pallets, 0, -1, Array.Empty<Issue>()));
        }

        [Test]
        public void OverflowIsNeverWrapped()
        {
            var huge = new Issue("A", 0, long.MaxValue);
            Assert.AreEqual(long.MaxValue, Calculate(Pallets, 0, 1, new[] { huge }).Result.Value.CostGrosz);
            Assert.Throws<OverflowException>(() => Calculate(Pallets, 0, 2, new[] { huge }));
            Assert.Throws<OverflowException>(() => Calculate(Pallets, 0, 1, new[] { huge, new Issue("B", 0, 1) }));
        }
    }
}
