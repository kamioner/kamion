using NUnit.Framework;
using Game.Gameplay;
using Feature = Game.Gameplay.CargoFit.Feature;
using Batch = Game.Gameplay.QuarryWashWater.Batch;
using Status = Game.Gameplay.QuarryWashWater.Status;
// WORKING_VALUE

namespace Game.Tests.EditMode
{
    public class B3508Tests
    {
        [Test]
        public void FullRecovery()
        {
            Batch[] batches = new Batch[] { new Batch("Z", 80, 80), new Batch("A", 10, 0) };
            var result = QuarryWashWater.Calculate(Feature.LooseBulk, 20, 80, batches);
            Assert.That(result.Status, Is.EqualTo(Status.Success));
            Assert.That(result.TopUpLiters, Is.EqualTo((long?)60));
        }

        [Test]
        public void LaterPeak()
        {
            Batch[] batches = new Batch[] { new Batch("Z", 60, 20), new Batch("A", 55, 50) };
            var result = QuarryWashWater.Calculate(Feature.LooseBulk, 25, 100, batches);
            Assert.That(result.Status, Is.EqualTo(Status.Success));
            Assert.That(result.TopUpLiters, Is.EqualTo((long?)70));
            Assert.That(batches[0].Id, Is.EqualTo("Z"));
            Assert.That(batches[1].Id, Is.EqualTo("A"));
        }

        [Test]
        public void Enough()
        {
            Batch[] batches = new Batch[] { new Batch("Z", 60, 20), new Batch("A", 55, 50) };
            var result = QuarryWashWater.Calculate(Feature.LooseBulk, 95, 100, batches);
            Assert.That(result.Status, Is.EqualTo(Status.Success));
            Assert.That(result.TopUpLiters, Is.EqualTo((long?)0));
        }

        [Test]
        public void TooSmall()
        {
            Batch[] batches = new Batch[] { new Batch("Z", 60, 20), new Batch("A", 55, 50) };
            var result = QuarryWashWater.Calculate(Feature.LooseBulk, 25, 94, batches);
            Assert.That(result.Status, Is.EqualTo(Status.Impossible));
            Assert.That(result.TopUpLiters, Is.EqualTo((long?)null));
        }

        [Test]
        public void Empty()
        {
            Batch[] batches = new Batch[] {  };
            var result = QuarryWashWater.Calculate(Feature.LooseBulk, 0, 0, batches);
            Assert.That(result.Status, Is.EqualTo(Status.Success));
            Assert.That(result.TopUpLiters, Is.EqualTo((long?)0));
        }

        [Test]
        public void Negative()
        {
            Batch[] batches = new Batch[] {  };
            var result = QuarryWashWater.Calculate(Feature.LooseBulk, -1, 2, batches);
            Assert.That(result.Status, Is.EqualTo(Status.InvalidInput));
            Assert.That(result.TopUpLiters, Is.EqualTo((long?)null));
        }

        [Test]
        public void Overfilled()
        {
            Batch[] batches = new Batch[] {  };
            var result = QuarryWashWater.Calculate(Feature.LooseBulk, 3, 2, batches);
            Assert.That(result.Status, Is.EqualTo(Status.InvalidInput));
            Assert.That(result.TopUpLiters, Is.EqualTo((long?)null));
        }

        [Test]
        public void BadDraw()
        {
            Batch[] batches = new Batch[] { new Batch("Z", -1, 0) };
            var result = QuarryWashWater.Calculate(Feature.LooseBulk, 0, 2, batches);
            Assert.That(result.Status, Is.EqualTo(Status.InvalidInput));
            Assert.That(result.TopUpLiters, Is.EqualTo((long?)null));
        }

        [Test]
        public void BadReturn()
        {
            Batch[] batches = new Batch[] { new Batch("Z", 1, -1) };
            var result = QuarryWashWater.Calculate(Feature.LooseBulk, 0, 2, batches);
            Assert.That(result.Status, Is.EqualTo(Status.InvalidInput));
            Assert.That(result.TopUpLiters, Is.EqualTo((long?)null));
        }

        [Test]
        public void ExcessReturn()
        {
            Batch[] batches = new Batch[] { new Batch("Z", 1, 2) };
            var result = QuarryWashWater.Calculate(Feature.LooseBulk, 0, 2, batches);
            Assert.That(result.Status, Is.EqualTo(Status.InvalidInput));
            Assert.That(result.TopUpLiters, Is.EqualTo((long?)null));
        }

        [Test]
        public void BlankId()
        {
            Batch[] batches = new Batch[] { new Batch(" ", 1, 1) };
            var result = QuarryWashWater.Calculate(Feature.LooseBulk, 0, 2, batches);
            Assert.That(result.Status, Is.EqualTo(Status.InvalidInput));
            Assert.That(result.TopUpLiters, Is.EqualTo((long?)null));
        }

        [Test]
        public void InvalidAfterImpossible()
        {
            Batch[] batches = new Batch[] { new Batch("Z", 3, 0), new Batch("A", 1, 2) };
            var result = QuarryWashWater.Calculate(Feature.LooseBulk, 0, 2, batches);
            Assert.That(result.Status, Is.EqualTo(Status.InvalidInput));
            Assert.That(result.TopUpLiters, Is.EqualTo((long?)null));
        }

        [Test]
        public void MissingSeries()
        {
            Batch[] batches = null;
            var result = QuarryWashWater.Calculate(Feature.LooseBulk, 0, 2, batches);
            Assert.That(result.Status, Is.EqualTo(Status.InvalidInput));
            Assert.That(result.TopUpLiters, Is.EqualTo((long?)null));
        }

        [Test]
        public void Unknown()
        {
            Batch[] batches = null;
            var result = QuarryWashWater.Calculate(null, -1, 0, batches);
            Assert.That(result.Status, Is.EqualTo(Status.Unknown));
            Assert.That(result.TopUpLiters, Is.EqualTo((long?)null));
        }

        [Test]
        public void Incompatible()
        {
            Batch[] batches = null;
            var result = QuarryWashWater.Calculate(Feature.None, -1, 0, batches);
            Assert.That(result.Status, Is.EqualTo(Status.Incompatible));
            Assert.That(result.TopUpLiters, Is.EqualTo((long?)null));
        }

        [Test]
        public void Overflow()
        {
            Batch[] batches = new Batch[] { new Batch("Z", long.MaxValue, 0), new Batch("A", 1, 0) };
            var result = QuarryWashWater.Calculate(Feature.LooseBulk, 0, long.MaxValue, batches);
            Assert.That(result.Status, Is.EqualTo(Status.Impossible));
            Assert.That(result.TopUpLiters, Is.EqualTo((long?)null));
        }

        [Test]
        public void Limit()
        {
            Batch[] batches = new Batch[] { new Batch("Z", long.MaxValue, long.MaxValue), new Batch("A", long.MaxValue, 0) };
            var result = QuarryWashWater.Calculate(Feature.LooseBulk, 0, long.MaxValue, batches);
            Assert.That(result.Status, Is.EqualTo(Status.Success));
            Assert.That(result.TopUpLiters, Is.EqualTo((long?)long.MaxValue));
        }
    }
}
