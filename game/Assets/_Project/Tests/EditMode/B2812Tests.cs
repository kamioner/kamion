using NUnit.Framework;
using Game.Gameplay;
using Feature = Game.Gameplay.CargoFit.Feature;
using Status = Game.Gameplay.NurseryBuffer.Status;

// WORKING_VALUE
namespace Game.Tests.EditMode
{
    public class B2812Tests
    {
        [Test]
        public void UnsortedHistory()
        {
            var result = NurseryBuffer.Check(Feature.Pallets, 8, 3, 10, new (long, int)[] { (10, 2), (11, -9), (4, 3), (10, -4) });
            Assert.That(result.Status, Is.EqualTo(Status.Success));
            Assert.That(result.FreePallets, Is.EqualTo(4));
        }

        [Test]
        public void IssueAtDelivery()
        {
            var result = NurseryBuffer.Check(Feature.Pallets, 8, 8, 10, new (long, int)[] { (10, -3) });
            Assert.That(result.Status, Is.EqualTo(Status.Success));
            Assert.That(result.FreePallets, Is.EqualTo(3));
        }

        [Test]
        public void EarlierDeficit()
        {
            var result = NurseryBuffer.Check(Feature.Pallets, 8, 1, 10, new (long, int)[] { (5, 3), (4, -2) });
            Assert.That(result.Status, Is.EqualTo(Status.InvalidInput));
            Assert.That(result.FreePallets, Is.EqualTo(0));
        }

        [Test]
        public void IssueBeforeReceipt()
        {
            var result = NurseryBuffer.Check(Feature.Pallets, 8, 0, 10, new (long, int)[] { (10, 2), (10, -1) });
            Assert.That(result.Status, Is.EqualTo(Status.InvalidInput));
            Assert.That(result.FreePallets, Is.EqualTo(0));
        }

        [Test]
        public void Full()
        {
            var result = NurseryBuffer.Check(Feature.Pallets, 8, 6, 10, new (long, int)[] { (10, 2) });
            Assert.That(result.Status, Is.EqualTo(Status.NoSolution));
            Assert.That(result.FreePallets, Is.EqualTo(0));
        }

        [Test]
        public void Overflow()
        {
            var result = NurseryBuffer.Check(Feature.Pallets, int.MaxValue, int.MaxValue, 10, new (long, int)[] { (1, 1) });
            Assert.That(result.Status, Is.EqualTo(Status.InvalidInput));
            Assert.That(result.FreePallets, Is.EqualTo(0));
        }

        [Test]
        public void ExtremeIssue()
        {
            var result = NurseryBuffer.Check(Feature.Pallets, 8, 1, 10, new (long, int)[] { (1, int.MinValue) });
            Assert.That(result.Status, Is.EqualTo(Status.InvalidInput));
            Assert.That(result.FreePallets, Is.EqualTo(0));
        }

        [Test]
        public void BadInitial()
        {
            var result = NurseryBuffer.Check(Feature.Pallets, 8, 9, 10, new (long, int)[] {  });
            Assert.That(result.Status, Is.EqualTo(Status.InvalidInput));
            Assert.That(result.FreePallets, Is.EqualTo(0));
        }

        [Test]
        public void ZeroDelta()
        {
            var result = NurseryBuffer.Check(Feature.Pallets, 8, 1, 10, new (long, int)[] { (1, 0) });
            Assert.That(result.Status, Is.EqualTo(Status.InvalidInput));
            Assert.That(result.FreePallets, Is.EqualTo(0));
        }

        [Test]
        public void NegativeMinute()
        {
            var result = NurseryBuffer.Check(Feature.Pallets, 8, 1, 10, new (long, int)[] { (-1, 2) });
            Assert.That(result.Status, Is.EqualTo(Status.InvalidInput));
            Assert.That(result.FreePallets, Is.EqualTo(0));
        }

        [Test]
        public void MissingHistory()
        {
            var result = NurseryBuffer.Check(Feature.Pallets, 8, 1, 10, null);
            Assert.That(result.Status, Is.EqualTo(Status.InvalidInput));
            Assert.That(result.FreePallets, Is.EqualTo(0));
        }

        [Test]
        public void MissingDeclaration()
        {
            var result = NurseryBuffer.Check(null, -1, 0, -1, null);
            Assert.That(result.Status, Is.EqualTo(Status.Unknown));
            Assert.That(result.FreePallets, Is.EqualTo(0));
        }

        [Test]
        public void NoPallets()
        {
            var result = NurseryBuffer.Check(Feature.None, -1, 0, -1, null);
            Assert.That(result.Status, Is.EqualTo(Status.Incompatible));
            Assert.That(result.FreePallets, Is.EqualTo(0));
        }
    }
}
