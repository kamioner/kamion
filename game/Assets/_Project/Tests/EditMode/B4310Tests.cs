using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.StageFreightPause;

namespace Game.Tests
{
    // B-4310. Example minutes are WORKING_VALUE.
    public sealed class B4310Tests
    {
        [Test]
        public void NoBreak()
        {
            var pauses = new Pause[] {  };
            var result = Calculate(CargoFit.Feature.Pallets, 10, 5, pauses);
            Assert.AreEqual(Outcome.Completed, result.Status);
            Assert.AreEqual(15, result.EndMinute);
            Assert.AreEqual(0, result.IdleMinutes);
        }

        [Test]
        public void Inside()
        {
            var pauses = new Pause[] { new Pause("a", 10, 20) };
            var result = Calculate(CargoFit.Feature.Pallets, 12, 5, pauses);
            Assert.AreEqual(Outcome.Completed, result.Status);
            Assert.AreEqual(25, result.EndMinute);
            Assert.AreEqual(8, result.IdleMinutes);
        }

        [Test]
        public void AtStart()
        {
            var pauses = new Pause[] { new Pause("a", 10, 20) };
            var result = Calculate(CargoFit.Feature.Pallets, 10, 5, pauses);
            Assert.AreEqual(Outcome.Completed, result.Status);
            Assert.AreEqual(25, result.EndMinute);
            Assert.AreEqual(10, result.IdleMinutes);
        }

        [Test]
        public void AtEnd()
        {
            var pauses = new Pause[] { new Pause("a", 10, 20) };
            var result = Calculate(CargoFit.Feature.Pallets, 20, 5, pauses);
            Assert.AreEqual(Outcome.Completed, result.Status);
            Assert.AreEqual(25, result.EndMinute);
            Assert.AreEqual(0, result.IdleMinutes);
        }

        [Test]
        public void FinishAtClosure()
        {
            var pauses = new Pause[] { new Pause("a", 10, 20) };
            var result = Calculate(CargoFit.Feature.Pallets, 5, 5, pauses);
            Assert.AreEqual(Outcome.Completed, result.Status);
            Assert.AreEqual(10, result.EndMinute);
            Assert.AreEqual(0, result.IdleMinutes);
        }

        [Test]
        public void ResumeTwice()
        {
            var pauses = new Pause[] { new Pause("a", 8, 10), new Pause("b", 12, 16) };
            var result = Calculate(CargoFit.Feature.Pallets, 5, 10, pauses);
            Assert.AreEqual(Outcome.Completed, result.Status);
            Assert.AreEqual(21, result.EndMinute);
            Assert.AreEqual(6, result.IdleMinutes);
        }

        [Test]
        public void Overlap()
        {
            var pauses = new Pause[] { new Pause("b", 12, 20), new Pause("a", 8, 15), new Pause("A", 8, 15), new Pause("c", 13, 14), new Pause("d", 20, 21) };
            var result = Calculate(CargoFit.Feature.Pallets, 5, 10, pauses);
            Assert.AreEqual(Outcome.Completed, result.Status);
            Assert.AreEqual(28, result.EndMinute);
            Assert.AreEqual(13, result.IdleMinutes);
            Assert.AreEqual("b", pauses[0].Id);
        }

        [Test]
        public void ExactLimit()
        {
            var pauses = new Pause[] {  };
            var result = Calculate(CargoFit.Feature.Pallets, long.MaxValue - 1, 1, pauses);
            Assert.AreEqual(Outcome.Completed, result.Status);
            Assert.AreEqual(long.MaxValue, result.EndMinute);
            Assert.AreEqual(0, result.IdleMinutes);
        }

        [Test]
        public void Overflow()
        {
            var pauses = new Pause[] {  };
            var result = Calculate(CargoFit.Feature.Pallets, long.MaxValue, 1, pauses);
            Assert.AreEqual(Outcome.NoSolution, result.Status);
            Assert.AreEqual(null, result.EndMinute);
            Assert.AreEqual(null, result.IdleMinutes);
        }

        [Test]
        public void Blocked()
        {
            var pauses = new Pause[] { new Pause("a", 0, long.MaxValue) };
            var result = Calculate(CargoFit.Feature.Pallets, 0, 1, pauses);
            Assert.AreEqual(Outcome.NoSolution, result.Status);
            Assert.AreEqual(null, result.EndMinute);
            Assert.AreEqual(null, result.IdleMinutes);
        }

        [Test]
        public void Negative()
        {
            var result = Calculate(CargoFit.Feature.Pallets, -1, 1, null);
            Assert.AreEqual(Outcome.InvalidData, result.Status);
            Assert.AreEqual(null, result.EndMinute);
            Assert.AreEqual(null, result.IdleMinutes);
        }

        [Test]
        public void EmptyWork()
        {
            var result = Calculate(CargoFit.Feature.Pallets, 0, 0, null);
            Assert.AreEqual(Outcome.InvalidData, result.Status);
            Assert.AreEqual(null, result.EndMinute);
            Assert.AreEqual(null, result.IdleMinutes);
        }

        [Test]
        public void NegativeWork()
        {
            var result = Calculate(CargoFit.Feature.Pallets, 0, -1, null);
            Assert.AreEqual(Outcome.InvalidData, result.Status);
            Assert.AreEqual(null, result.EndMinute);
            Assert.AreEqual(null, result.IdleMinutes);
        }

        [Test]
        public void Missing()
        {
            var result = Calculate(CargoFit.Feature.Pallets, 0, 1, null);
            Assert.AreEqual(Outcome.InvalidData, result.Status);
            Assert.AreEqual(null, result.EndMinute);
            Assert.AreEqual(null, result.IdleMinutes);
        }

        [Test]
        public void BlankId()
        {
            var pauses = new Pause[] { new Pause("", 2, 3) };
            var result = Calculate(CargoFit.Feature.Pallets, 0, 1, pauses);
            Assert.AreEqual(Outcome.InvalidData, result.Status);
            Assert.AreEqual(null, result.EndMinute);
            Assert.AreEqual(null, result.IdleMinutes);
        }

        [Test]
        public void Duplicate()
        {
            var pauses = new Pause[] { new Pause("a", 2, 3), new Pause("a", 4, 5) };
            var result = Calculate(CargoFit.Feature.Pallets, 0, 1, pauses);
            Assert.AreEqual(Outcome.InvalidData, result.Status);
            Assert.AreEqual(null, result.EndMinute);
            Assert.AreEqual(null, result.IdleMinutes);
        }

        [Test]
        public void BadStart()
        {
            var pauses = new Pause[] { new Pause("a", -1, 3) };
            var result = Calculate(CargoFit.Feature.Pallets, 0, 1, pauses);
            Assert.AreEqual(Outcome.InvalidData, result.Status);
            Assert.AreEqual(null, result.EndMinute);
            Assert.AreEqual(null, result.IdleMinutes);
        }

        [Test]
        public void EmptyRange()
        {
            var pauses = new Pause[] { new Pause("a", 2, 2) };
            var result = Calculate(CargoFit.Feature.Pallets, 0, 1, pauses);
            Assert.AreEqual(Outcome.InvalidData, result.Status);
            Assert.AreEqual(null, result.EndMinute);
            Assert.AreEqual(null, result.IdleMinutes);
        }

        [Test]
        public void Reversed()
        {
            var pauses = new Pause[] { new Pause("a", 3, 2) };
            var result = Calculate(CargoFit.Feature.Pallets, 0, 1, pauses);
            Assert.AreEqual(Outcome.InvalidData, result.Status);
            Assert.AreEqual(null, result.EndMinute);
            Assert.AreEqual(null, result.IdleMinutes);
        }

        [Test]
        public void UnknownCargo()
        {
            var result = Calculate(null, -1, 0, null);
            Assert.AreEqual(Outcome.Unknown, result.Status);
            Assert.AreEqual(null, result.EndMinute);
            Assert.AreEqual(null, result.IdleMinutes);
        }

        [Test]
        public void NoPallets()
        {
            var result = Calculate(CargoFit.Feature.None, -1, 0, null);
            Assert.AreEqual(Outcome.Incompatible, result.Status);
            Assert.AreEqual(null, result.EndMinute);
            Assert.AreEqual(null, result.IdleMinutes);
        }
    }
}
