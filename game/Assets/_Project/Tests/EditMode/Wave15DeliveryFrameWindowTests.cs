using System;
using Game.Telemetry;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic frame indices and times in milliseconds, not player measurements.
    public class Wave15DeliveryFrameWindowTests
    {
        [Test]
        public void BoundarySpikesBelongOnlyToTheStartingStage()
        {
            float[] run = { 12f, 16f, 95f, 14f, 17f, 13f, 120f, 15f };
            var approach = new DeliveryFrameWindow("approach", run, 0, 2);
            var acceptance = new DeliveryFrameWindow("acceptance", run, 2, 4);
            var drive = new DeliveryFrameWindow("drive", run, 4, 6);
            var payout = new DeliveryFrameWindow("payout", run, 6, run.Length);

            AssertWindow(approach, "approach", 2, 16f);
            AssertWindow(acceptance, "acceptance", 2, 95f);
            AssertWindow(drive, "drive", 2, 17f);
            AssertWindow(payout, "payout", 2, 120f);
            Assert.That(approach.Count + acceptance.Count + drive.Count + payout.Count, Is.EqualTo(run.Length));
        }

        static void AssertWindow(DeliveryFrameWindow window, string name, int count, float max)
        {
            Assert.That(window.Stage, Is.EqualTo(name));
            Assert.That(window.HasData, Is.True);
            Assert.That(window.Count, Is.EqualTo(count));
            Assert.That(window.MaxMs, Is.EqualTo(max));
            TestContext.WriteLine($"{name} [{window.StartInclusive},{window.EndExclusive}) count={window.Count} max={window.MaxMs} ms");
        }

        [TestCase(0)]
        [TestCase(1)]
        [TestCase(2)]
        public void EmptyStageHasNoMaximum(int boundary)
        {
            var empty = new DeliveryFrameWindow("wait", new[] { 95f, 120f }, boundary, boundary);
            Assert.That(empty.HasData, Is.False);
            Assert.That(empty.Count, Is.Zero);
            Assert.That(empty.MaxMs, Is.Null);
        }

        [Test]
        public void SingleZeroIsDataAndUnusedBufferCapacityIsExcluded()
        {
            float[] buffer = { 10f, 0f, 999f };
            AssertWindow(new DeliveryFrameWindow("payout", buffer.AsSpan(0, 2), 1, 2), "payout", 1, 0f);
        }

        [TestCase(-1, 1)]
        [TestCase(1, 0)]
        [TestCase(0, 2)]
        [TestCase(2, 2)]
        public void InvalidBoundsAreRejected(int start, int end)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                new DeliveryFrameWindow("drive", new[] { 12f }, start, end));
        }

        [TestCase(float.NaN)]
        [TestCase(float.PositiveInfinity)]
        [TestCase(-1f)]
        public void InvalidTimeOnlyAffectsItsOwnStage(float invalid)
        {
            float[] run = { 15f, invalid };
            AssertWindow(new DeliveryFrameWindow("drive", run, 0, 1), "drive", 1, 15f);
            Assert.Throws<ArgumentException>(() => new DeliveryFrameWindow("payout", run, 1, 2));
        }

        [Test]
        public void UnnamedStageIsRejected()
        {
            Assert.Throws<ArgumentException>(() => new DeliveryFrameWindow(" ", Array.Empty<float>(), 0, 0));
        }
    }
}
