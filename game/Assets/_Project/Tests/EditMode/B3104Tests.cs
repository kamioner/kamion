using Game.Gameplay;
using Feature = Game.Gameplay.CargoFit.Feature;
using Status = Game.Gameplay.IceCreamPrecool.Status;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    public class B3104Tests
    {
        // WORKING_VALUE
        const Feature Both = Feature.Pallets | Feature.Refrigeration;
        readonly (long, int)[] unsorted = { (5L, -1900), (1L, -1800), (4L, -1800), (3L, -1801) };

        [Test]
        public void Missing()
        {
            var result = IceCreamPrecool.Find(null, null, -1800, 0);
            Assert.That(result.Status, Is.EqualTo(Status.Unknown));
            Assert.That(result.ReadyMinute, Is.EqualTo((long?)null));
        }

        [Test]
        public void Empty()
        {
            var result = IceCreamPrecool.Find(Feature.None, null, -1800, 0);
            Assert.That(result.Status, Is.EqualTo(Status.Incompatible));
            Assert.That(result.ReadyMinute, Is.EqualTo((long?)null));
        }

        [Test]
        public void PalletsOnly()
        {
            var result = IceCreamPrecool.Find(Feature.Pallets, null, -1800, 0);
            Assert.That(result.Status, Is.EqualTo(Status.Incompatible));
            Assert.That(result.ReadyMinute, Is.EqualTo((long?)null));
        }

        [Test]
        public void ColdOnly()
        {
            var result = IceCreamPrecool.Find(Feature.Refrigeration, null, -1800, 0);
            Assert.That(result.Status, Is.EqualTo(Status.Incompatible));
            Assert.That(result.ReadyMinute, Is.EqualTo((long?)null));
        }

        [Test]
        public void FirstRun()
        {
            var result = IceCreamPrecool.Find(Both, unsorted, -1800, 2);
            Assert.That(result.Status, Is.EqualTo(Status.Ready));
            Assert.That(result.ReadyMinute, Is.EqualTo((long?)4));
            CollectionAssert.AreEqual(new[] { (5L, -1900), (1L, -1800), (4L, -1800), (3L, -1801) }, unsorted);
        }

        [Test]
        public void Gap()
        {
            var result = IceCreamPrecool.Find(Both, new[] { (1L, -1800), (3L, -1801) }, -1800, 2);
            Assert.That(result.Status, Is.EqualTo(Status.NoSolution));
            Assert.That(result.ReadyMinute, Is.EqualTo((long?)null));
        }

        [Test]
        public void WarmReset()
        {
            var result = IceCreamPrecool.Find(Both, new[] { (0L, -1800), (1L, -1799), (2L, -1800) }, -1800, 2);
            Assert.That(result.Status, Is.EqualTo(Status.NoSolution));
            Assert.That(result.ReadyMinute, Is.EqualTo((long?)null));
        }

        [Test]
        public void DuplicateAfterSuccess()
        {
            var result = IceCreamPrecool.Find(Both, new[] { (0L, -1800), (2L, -1800), (2L, -1799) }, -1800, 1);
            Assert.That(result.Status, Is.EqualTo(Status.InvalidInput));
            Assert.That(result.ReadyMinute, Is.EqualTo((long?)null));
        }

        [Test]
        public void Zero()
        {
            var result = IceCreamPrecool.Find(Both, unsorted, -1800, 0);
            Assert.That(result.Status, Is.EqualTo(Status.InvalidInput));
            Assert.That(result.ReadyMinute, Is.EqualTo((long?)null));
        }

        [Test]
        public void Negative()
        {
            var result = IceCreamPrecool.Find(Both, unsorted, -1800, -1);
            Assert.That(result.Status, Is.EqualTo(Status.InvalidInput));
            Assert.That(result.ReadyMinute, Is.EqualTo((long?)null));
        }

        [Test]
        public void BeforeEpoch()
        {
            var result = IceCreamPrecool.Find(Both, new[] { (-1L, -1800) }, -1800, 1);
            Assert.That(result.Status, Is.EqualTo(Status.InvalidInput));
            Assert.That(result.ReadyMinute, Is.EqualTo((long?)null));
        }

        [Test]
        public void NullLog()
        {
            var result = IceCreamPrecool.Find(Both, null, -1800, 1);
            Assert.That(result.Status, Is.EqualTo(Status.InvalidInput));
            Assert.That(result.ReadyMinute, Is.EqualTo((long?)null));
        }

        [Test]
        public void EmptyLog()
        {
            var result = IceCreamPrecool.Find(Both, new (long, int)[0], -1800, 1);
            Assert.That(result.Status, Is.EqualTo(Status.NoSolution));
            Assert.That(result.ReadyMinute, Is.EqualTo((long?)null));
        }

        [Test]
        public void LastMinute()
        {
            var result = IceCreamPrecool.Find(Both, new[] { (long.MaxValue, -1800), (long.MaxValue - 1, -1900) }, -1800, 2);
            Assert.That(result.Status, Is.EqualTo(Status.Ready));
            Assert.That(result.ReadyMinute, Is.EqualTo((long?)long.MaxValue));
        }
    }
}
