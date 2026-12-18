using NUnit.Framework;
using Game.Gameplay;
using Feature = Game.Gameplay.CargoFit.Feature;
using Status = Game.Gameplay.ExhibitWall.Status;

// B-2905 WORKING_VALUE
namespace Game.Tests.EditMode
{
    public class B2905Tests
    {
        [Test]
        public void Best()
        {
            var result = ExhibitWall.Assign(Feature.Pallets, new long[] { 300, 400, 200 }, 20,
                new (string, long)[] { ("L", 1200L), ("S", 939L), ("a", 960L), ("Z", 960L) });
            Assert.That(result.Outcome, Is.EqualTo(Status.Assigned));
            Assert.That(result.SegmentId, Is.EqualTo("Z"));
            Assert.That(result.SpareMm, Is.EqualTo(20L));
        }

        [Test]
        public void Single()
        {
            var result = ExhibitWall.Assign(Feature.Pallets, new long[] { 500 }, long.MaxValue,
                new (string, long)[] { ("A", 500L) });
            Assert.That(result.Outcome, Is.EqualTo(Status.Assigned));
            Assert.That(result.SegmentId, Is.EqualTo("A"));
            Assert.That(result.SpareMm, Is.EqualTo(0L));
        }

        [Test]
        public void Unknown()
        {
            var result = ExhibitWall.Assign(null, null, -1,
                null);
            Assert.That(result.Outcome, Is.EqualTo(Status.Unknown));
            Assert.That(result.SegmentId, Is.Null);
            Assert.That(result.SpareMm, Is.Null);
        }

        [Test]
        public void Incompatible()
        {
            var result = ExhibitWall.Assign(Feature.None, null, -1,
                null);
            Assert.That(result.Outcome, Is.EqualTo(Status.Incompatible));
            Assert.That(result.SegmentId, Is.Null);
            Assert.That(result.SpareMm, Is.Null);
        }

        [Test]
        public void Short()
        {
            var result = ExhibitWall.Assign(Feature.Pallets, new long[] { 300, 400 }, 20,
                new (string, long)[] { ("A", 719L) });
            Assert.That(result.Outcome, Is.EqualTo(Status.NoFit));
            Assert.That(result.SegmentId, Is.Null);
            Assert.That(result.SpareMm, Is.Null);
        }

        [Test]
        public void EmptyWall()
        {
            var result = ExhibitWall.Assign(Feature.Pallets, new long[] { 1 }, 0,
                new (string, long)[] {  });
            Assert.That(result.Outcome, Is.EqualTo(Status.NoFit));
            Assert.That(result.SegmentId, Is.Null);
            Assert.That(result.SpareMm, Is.Null);
        }

        [Test]
        public void BlankId()
        {
            var result = ExhibitWall.Assign(Feature.Pallets, new long[] { 1 }, 0,
                new (string, long)[] { ("A", 1L), (" ", 2L) });
            Assert.That(result.Outcome, Is.EqualTo(Status.InvalidInput));
            Assert.That(result.SegmentId, Is.Null);
            Assert.That(result.SpareMm, Is.Null);
        }

        [Test]
        public void NegativeLength()
        {
            var result = ExhibitWall.Assign(Feature.Pallets, new long[] { 1 }, 0,
                new (string, long)[] { ("A", -1L) });
            Assert.That(result.Outcome, Is.EqualTo(Status.InvalidInput));
            Assert.That(result.SegmentId, Is.Null);
            Assert.That(result.SpareMm, Is.Null);
        }

        [Test]
        public void NegativeWidth()
        {
            var result = ExhibitWall.Assign(Feature.Pallets, new long[] { -1 }, 0,
                new (string, long)[] { ("A", 1L) });
            Assert.That(result.Outcome, Is.EqualTo(Status.InvalidInput));
            Assert.That(result.SegmentId, Is.Null);
            Assert.That(result.SpareMm, Is.Null);
        }

        [Test]
        public void NegativeGap()
        {
            var result = ExhibitWall.Assign(Feature.Pallets, new long[] { 1 }, -1,
                new (string, long)[] { ("A", 1L) });
            Assert.That(result.Outcome, Is.EqualTo(Status.InvalidInput));
            Assert.That(result.SegmentId, Is.Null);
            Assert.That(result.SpareMm, Is.Null);
        }

        [Test]
        public void EmptySeries()
        {
            var result = ExhibitWall.Assign(Feature.Pallets, new long[] {  }, 0,
                new (string, long)[] { ("A", 1L) });
            Assert.That(result.Outcome, Is.EqualTo(Status.InvalidInput));
            Assert.That(result.SegmentId, Is.Null);
            Assert.That(result.SpareMm, Is.Null);
        }

        [Test]
        public void OverflowWidth()
        {
            var result = ExhibitWall.Assign(Feature.Pallets, new long[] { long.MaxValue, 1 }, 0,
                new (string, long)[] { ("A", 1L) });
            Assert.That(result.Outcome, Is.EqualTo(Status.InvalidInput));
            Assert.That(result.SegmentId, Is.Null);
            Assert.That(result.SpareMm, Is.Null);
        }

        [Test]
        public void OverflowGap()
        {
            var result = ExhibitWall.Assign(Feature.Pallets, new long[] { long.MaxValue, 0 }, 1,
                new (string, long)[] { ("A", 1L) });
            Assert.That(result.Outcome, Is.EqualTo(Status.InvalidInput));
            Assert.That(result.SegmentId, Is.Null);
            Assert.That(result.SpareMm, Is.Null);
        }
    }
}
