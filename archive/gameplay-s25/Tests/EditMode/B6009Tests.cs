using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.BilliardClubLift;

namespace Game.Tests.EditMode
{
    public class B6009Tests
    {
        // WORKING_VALUE: synthetic fixtures in mm and g.
        private static readonly Crate Box = new Crate("box", 2000, 900, 800, 300000);
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void TurnBeforeEntryAtExactLimits()
        {
            var lift = new Lift("club", 900, 800, 900, 2000, 800, 300000);
            var result = Check(Box, lift, Pallets | CargoFit.Feature.Refrigeration);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Verdict);
            Assert.AreEqual(Refusal.DoorWidth | Refusal.CabinWidth, result.Straight);
            Assert.AreEqual(Refusal.None, result.Turned90);
            Assert.AreEqual(true, result.CanEnter);
        }

        [Test]
        public void CannotCombineTwoDifferentOrientations()
        {
            var result = Check(Box, new Lift("club", 900, 800, 2000, 900, 800, 300000), Pallets);
            Assert.AreEqual(Refusal.DoorWidth, result.Straight);
            Assert.AreEqual(Refusal.CabinDepth, result.Turned90);
            Assert.AreEqual(false, result.CanEnter);
        }

        [Test]
        public void StraightOnlyIsRepeatable()
        {
            var lift = new Lift("club", 2000, 800, 2000, 1999, 800, 300000);
            var result = Check(Box, lift, Pallets);
            Assert.AreEqual(Refusal.None, result.Straight);
            Assert.AreEqual(Refusal.CabinDepth, result.Turned90);
            Assert.AreEqual(true, result.CanEnter);
            Assert.AreEqual(result, Check(Box, lift, Pallets));
            Assert.AreEqual(2000, Box.WidthMm);
            Assert.AreEqual(1999, lift.CabinDepthMm);
        }

        [Test]
        public void OneGramTooHeavyBlocksBoth()
        {
            var result = Check(Box, new Lift("club", 2000, 800, 2000, 2000, 800, 299999), Pallets);
            Assert.AreEqual(Refusal.Overload, result.Straight);
            Assert.AreEqual(Refusal.Overload, result.Turned90);
            Assert.AreEqual(false, result.CanEnter);
        }

        [Test]
        public void TurningCannotFixHeight()
        {
            var result = Check(Box, new Lift("club", 2000, 799, 2000, 2000, 799, 300000), Pallets);
            Assert.AreEqual(Refusal.DoorHeight | Refusal.CabinHeight, result.Straight);
            Assert.AreEqual(result.Straight, result.Turned90);
            Assert.AreEqual(false, result.CanEnter);
        }

        [Test]
        public void MaximumValuesFitBothWaysWithoutOverflow()
        {
            const int m = int.MaxValue;
            var result = Check(new Crate("box", m, m, m, long.MaxValue),
                new Lift("club", m, m, m, m, m, long.MaxValue), Pallets);
            Assert.AreEqual(Refusal.None, result.Straight);
            Assert.AreEqual(Refusal.None, result.Turned90);
            Assert.AreEqual(true, result.CanEnter);
        }

        [Test]
        public void CargoGateSkipsEvenInvalidGeometry()
        {
            VerifySkipped(null, CargoFit.Verdict.Unknown);
            VerifySkipped((CargoFit.Feature)128, CargoFit.Verdict.Unknown);
            VerifySkipped(CargoFit.Feature.None, CargoFit.Verdict.Incompatible);
            VerifySkipped(CargoFit.Feature.LooseBulk, CargoFit.Verdict.Incompatible);
        }

        private static void VerifySkipped(CargoFit.Feature? declared, CargoFit.Verdict expected)
        {
            var result = Check(default, default, declared);
            Assert.AreEqual(expected, result.Verdict);
            Assert.AreEqual(null, result.Straight);
            Assert.AreEqual(null, result.Turned90);
            Assert.AreEqual(false, result.CanEnter);
        }

        [Test]
        public void BadDataThrowsInsteadOfRefusingEntry()
        {
            var lift = new Lift("club", 900, 800, 900, 2000, 800, 300000);
            Assert.Throws<ArgumentException>(() => Check(default, lift, Pallets));
            Assert.Throws<ArgumentException>(() => Check(Box, new Lift(" ", 1, 1, 1, 1, 1, 1), Pallets));
            Assert.Throws<ArgumentOutOfRangeException>(() => Check(new Crate("b", 0, 1, 1, 1), lift, Pallets));
            Assert.Throws<ArgumentOutOfRangeException>(() => Check(new Crate("b", 1, 1, 1, -1), lift, Pallets));
            Assert.Throws<ArgumentOutOfRangeException>(() => Check(Box, new Lift("l", 1, 1, 1, 0, 1, 1), Pallets));
            Assert.Throws<ArgumentOutOfRangeException>(() => Check(Box, new Lift("l", 1, 1, 1, 1, 1, 0), Pallets));
        }
    }
}
