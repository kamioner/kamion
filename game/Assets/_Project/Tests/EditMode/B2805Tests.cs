using Game.Gameplay;
using Level = Game.Gameplay.NurseryRack.Level;
using Status = Game.Gameplay.NurseryRack.Status;
using Feature = Game.Gameplay.CargoFit.Feature;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    public class B2805Tests
    {
        // WORKING_VALUE
        static readonly Level[] Rack =
        {
            new Level(new long[] { 100, 180, 120 }, 10, 20),
            new Level(new long[] { 220, 310 }, 15, 35)
        };

        [Test]
        public void ExactLimit()
        {
            var result = NurseryRack.Check(Feature.Pallets, 570, Rack);
            Assert.That(result.Outcome, Is.EqualTo(Status.Fits));
            Assert.That(result.TotalMm, Is.EqualTo(570));
            Assert.That(result.FirstOverLimitLevel, Is.Null);
        }

        [Test]
        public void SecondLevel()
        {
            var result = NurseryRack.Check(Feature.Pallets, 569, Rack);
            Assert.That(result.Outcome, Is.EqualTo(Status.NoSolution));
            Assert.That(result.TotalMm, Is.EqualTo(570));
            Assert.That(result.FirstOverLimitLevel, Is.EqualTo(2));
        }

        [Test]
        public void FirstExcessPreserved()
        {
            var result = NurseryRack.Check(Feature.Pallets, 209, Rack);
            Assert.That(result.Outcome, Is.EqualTo(Status.NoSolution));
            Assert.That(result.TotalMm, Is.EqualTo(570));
            Assert.That(result.FirstOverLimitLevel, Is.EqualTo(1));
        }

        [Test]
        public void MissingDeclaration()
        {
            var result = NurseryRack.Check(null, -1, null);
            Assert.That(result.Outcome, Is.EqualTo(Status.Unknown));
            Assert.That(result.TotalMm, Is.Null);
            Assert.That(result.FirstOverLimitLevel, Is.Null);
        }

        [Test]
        public void NoPallets()
        {
            var result = NurseryRack.Check(Feature.None, -1, null);
            Assert.That(result.Outcome, Is.EqualTo(Status.Incompatible));
            Assert.That(result.TotalMm, Is.Null);
            Assert.That(result.FirstOverLimitLevel, Is.Null);
        }

        [Test]
        public void MissingLevels()
        {
            var result = NurseryRack.Check(Feature.Pallets, 570, null);
            Assert.That(result.Outcome, Is.EqualTo(Status.InvalidInput));
            Assert.That(result.TotalMm, Is.Null);
            Assert.That(result.FirstOverLimitLevel, Is.Null);
        }

        [Test]
        public void EmptyLevels()
        {
            var result = NurseryRack.Check(Feature.Pallets, 570, new Level[0]);
            Assert.That(result.Outcome, Is.EqualTo(Status.InvalidInput));
            Assert.That(result.TotalMm, Is.Null);
            Assert.That(result.FirstOverLimitLevel, Is.Null);
        }

        [Test]
        public void BadLimit()
        {
            var result = NurseryRack.Check(Feature.Pallets, 0, Rack);
            Assert.That(result.Outcome, Is.EqualTo(Status.InvalidInput));
            Assert.That(result.TotalMm, Is.Null);
            Assert.That(result.FirstOverLimitLevel, Is.Null);
        }

        [Test]
        public void MissingTrays()
        {
            var result = NurseryRack.Check(Feature.Pallets, 570, new Level[] { default });
            Assert.That(result.Outcome, Is.EqualTo(Status.InvalidInput));
            Assert.That(result.TotalMm, Is.Null);
            Assert.That(result.FirstOverLimitLevel, Is.Null);
        }

        [Test]
        public void EmptyTrays()
        {
            var result = NurseryRack.Check(Feature.Pallets, 570, new[] { new Level(new long[0], 0, 0) });
            Assert.That(result.Outcome, Is.EqualTo(Status.InvalidInput));
            Assert.That(result.TotalMm, Is.Null);
            Assert.That(result.FirstOverLimitLevel, Is.Null);
        }

        [Test]
        public void InvalidAfterExcess()
        {
            var result = NurseryRack.Check(Feature.Pallets, 1, new[] { Rack[0], new Level(new long[] { 10, -1 }, 0, 0) });
            Assert.That(result.Outcome, Is.EqualTo(Status.InvalidInput));
            Assert.That(result.TotalMm, Is.Null);
            Assert.That(result.FirstOverLimitLevel, Is.Null);
        }

        [Test]
        public void NegativeShelf()
        {
            var result = NurseryRack.Check(Feature.Pallets, 570, new[] { new Level(new long[] { 10 }, -1, 0) });
            Assert.That(result.Outcome, Is.EqualTo(Status.InvalidInput));
            Assert.That(result.TotalMm, Is.Null);
            Assert.That(result.FirstOverLimitLevel, Is.Null);
        }

        [Test]
        public void NegativeClearance()
        {
            var result = NurseryRack.Check(Feature.Pallets, 570, new[] { new Level(new long[] { 10 }, 0, -1) });
            Assert.That(result.Outcome, Is.EqualTo(Status.InvalidInput));
            Assert.That(result.TotalMm, Is.Null);
            Assert.That(result.FirstOverLimitLevel, Is.Null);
        }

        [Test]
        public void MaxValue()
        {
            var result = NurseryRack.Check(Feature.Pallets, long.MaxValue, new[] { new Level(new[] { long.MaxValue }, 0, 0) });
            Assert.That(result.Outcome, Is.EqualTo(Status.Fits));
            Assert.That(result.TotalMm, Is.EqualTo(long.MaxValue));
            Assert.That(result.FirstOverLimitLevel, Is.Null);
        }

        [Test]
        public void Overflow()
        {
            var result = NurseryRack.Check(Feature.Pallets, long.MaxValue, new[] { Rack[0], new Level(new[] { long.MaxValue }, 0, 0) });
            Assert.That(result.Outcome, Is.EqualTo(Status.InvalidInput));
            Assert.That(result.TotalMm, Is.Null);
            Assert.That(result.FirstOverLimitLevel, Is.Null);
        }
    }
}
