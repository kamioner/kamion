using System;
using Game.Gameplay;
using NUnit.Framework;
using Stay = Game.Gameplay.GlazingRackShock.Stay;
using Sample = Game.Gameplay.GlazingRackShock.Sample;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: fictional rack stays, shock samples and mm/s² threshold.
    public sealed class B9010Tests
    {
        private const long Threshold = 1500;

        private static Stay[] TypicalStays() => new[]
        {
            new Stay("B", 10, 25),
            new Stay("A", 0, 30),
            new Stay("C", 0, 10)
        };

        private static Sample[] TypicalSamples() => new[]
        {
            new Sample("s1", 5, 900),
            new Sample("s2", 12, -1800),
            new Sample("s3", 18, 1500),
            new Sample("s4", 25, 2100)
        };

        private static void AssertInspect(GlazingRackShock.Result result,
            params (string RackId, long FirstAlarmMinute)[] expected)
        {
            Assert.AreEqual(GlazingRackShock.Status.Inspect, result.State);
            Assert.AreEqual(expected.Length, result.Racks.Count);
            for (int i = 0; i < expected.Length; i++)
            {
                Assert.AreEqual(expected[i].RackId, result.Racks[i].RackId);
                Assert.AreEqual(expected[i].FirstAlarmMinute, result.Racks[i].FirstAlarmMinute);
            }
        }

        private static void AssertEmpty(GlazingRackShock.Result result, GlazingRackShock.Status status)
        {
            Assert.AreEqual(status, result.State);
            Assert.AreEqual(0, result.Racks.Count);
        }

        [Test]
        public void TypicalAlarmsFlagPresentRacksWithFirstMinute()
        {
            var result = GlazingRackShock.Evaluate(Threshold, TypicalStays(), TypicalSamples());
            AssertInspect(result, ("A", 12L), ("B", 12L));
        }

        [Test]
        public void AlarmAtRemovalMinuteSkipsTheRemovedRack()
        {
            var stays = new[] { new Stay("A", 0, 20), new Stay("B", 20, 40) };
            var samples = new[] { new Sample("hit", 20, 2000) };
            var result = GlazingRackShock.Evaluate(Threshold, stays, samples);
            AssertInspect(result, ("B", 20L));

            var onlyRemoved = GlazingRackShock.Evaluate(Threshold,
                new[] { new Stay("A", 0, 20) }, samples);
            AssertEmpty(onlyRemoved, GlazingRackShock.Status.NoSolution);
        }

        [Test]
        public void EqualThresholdAndIdleAlarmsAreNoSolution()
        {
            AssertEmpty(GlazingRackShock.Evaluate(Threshold, TypicalStays(),
                new[] { new Sample("eq", 12, 1500), new Sample("neg", 13, -1500) }),
                GlazingRackShock.Status.NoSolution);
            AssertEmpty(GlazingRackShock.Evaluate(Threshold, TypicalStays(), Array.Empty<Sample>()),
                GlazingRackShock.Status.NoSolution);
            AssertEmpty(GlazingRackShock.Evaluate(Threshold, Array.Empty<Stay>(), TypicalSamples()),
                GlazingRackShock.Status.NoSolution);
            AssertEmpty(GlazingRackShock.Evaluate(0, new[] { new Stay("A", 0, 5) },
                new[] { new Sample("z", 1, 0) }), GlazingRackShock.Status.NoSolution);
        }

        [Test]
        public void InvalidInputNeverReturnsPartialFlags()
        {
            var stays = TypicalStays();
            var samples = TypicalSamples();
            AssertEmpty(GlazingRackShock.Evaluate(-1, stays, samples), GlazingRackShock.Status.InvalidInput);
            AssertEmpty(GlazingRackShock.Evaluate(Threshold, null, samples), GlazingRackShock.Status.InvalidInput);
            AssertEmpty(GlazingRackShock.Evaluate(Threshold, stays, null), GlazingRackShock.Status.InvalidInput);
            AssertEmpty(GlazingRackShock.Evaluate(Threshold,
                new[] { new Stay("A", 0, 10), new Stay("A", 10, 20) }, samples),
                GlazingRackShock.Status.InvalidInput);
            AssertEmpty(GlazingRackShock.Evaluate(Threshold,
                new[] { new Stay(" ", 0, 10) }, samples), GlazingRackShock.Status.InvalidInput);
            AssertEmpty(GlazingRackShock.Evaluate(Threshold,
                new[] { new Stay(" A", 0, 10) }, samples), GlazingRackShock.Status.InvalidInput);
            AssertEmpty(GlazingRackShock.Evaluate(Threshold,
                new[] { new Stay("A", -1, 10) }, samples), GlazingRackShock.Status.InvalidInput);
            AssertEmpty(GlazingRackShock.Evaluate(Threshold,
                new[] { new Stay("A", 4, 4) }, samples), GlazingRackShock.Status.InvalidInput);
            AssertEmpty(GlazingRackShock.Evaluate(Threshold, stays,
                new[] { new Sample("s1", 5, 900), new Sample("s1", 6, 900) }),
                GlazingRackShock.Status.InvalidInput);
            AssertEmpty(GlazingRackShock.Evaluate(Threshold, stays,
                new[] { new Sample("late", 8, 900), new Sample("early", 7, 900) }),
                GlazingRackShock.Status.InvalidInput);
            AssertEmpty(GlazingRackShock.Evaluate(Threshold, stays,
                new[] { new Sample("neg", -1, 2000) }), GlazingRackShock.Status.InvalidInput);
        }

        [Test]
        public void RepeatKeepsOrdinalOrderAndLeavesInputsUnchanged()
        {
            var stays = TypicalStays();
            var samples = TypicalSamples();
            var stayCopy = (Stay[])stays.Clone();
            var sampleCopy = (Sample[])samples.Clone();
            var first = GlazingRackShock.Evaluate(Threshold, stays, samples);
            var second = GlazingRackShock.Evaluate(Threshold, stays, samples);
            AssertInspect(first, ("A", 12L), ("B", 12L));
            AssertInspect(second, ("A", 12L), ("B", 12L));
            CollectionAssert.AreEqual(stayCopy, stays);
            CollectionAssert.AreEqual(sampleCopy, samples);
            Assert.AreEqual("B", stays[0].Id);
            Assert.AreEqual("s1", samples[0].Id);
        }

        [Test]
        public void MinimumAccelerationAndMaximumMinutesStayExact()
        {
            var stays = new[] { new Stay("Z", 0, long.MaxValue) };
            var samples = new[] { new Sample("min", long.MaxValue - 1, long.MinValue) };
            var result = GlazingRackShock.Evaluate(long.MaxValue, stays, samples);
            AssertInspect(result, ("Z", long.MaxValue - 1));
        }
    }
}
