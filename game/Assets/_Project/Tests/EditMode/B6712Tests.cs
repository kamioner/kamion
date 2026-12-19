using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.BowlingLaneRelease;

namespace Game.Tests.EditMode
{
    public sealed class B6712Tests
    {
        // WORKING_VALUE: synthetic IDs and continuous simulation minutes.
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void LatestRequiredPartStartsAssemblyAcrossMidnight()
        {
            var result = Calculate(Pallets | CargoFit.Feature.Refrigeration,
                new[] { new Lane("A", new[] { "x", "y" }, 5) },
                new[] { new Delivery("x", 1439), new Delivery("y", 12), new Delivery("x", 1500) });
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Status);
            Assert.AreEqual(1444L, result.Releases[0].ReadyMinute);
        }

        [Test]
        public void LateSharedPartAndOrdinalTiesAreRepeatable()
        {
            var parts = new[] { "s", "x" };
            var lanes = new[] { new Lane("a", parts, 3), new Lane("Z", parts, 3),
                new Lane("z", new[] { "s" }, 0) };
            var events = new[] { new Delivery("s", 90), new Delivery("x", 8), new Delivery("s", 40) };
            for (int i = 0; i < 2; i++)
            {
                var releases = Calculate(Pallets, lanes, events).Releases;
                Assert.AreEqual(3, releases.Count);
                Assert.AreEqual("z", releases[0].LaneId);
                Assert.AreEqual(40L, releases[0].ReadyMinute);
                Assert.AreEqual("Z", releases[1].LaneId);
                Assert.AreEqual(43L, releases[1].ReadyMinute);
                Assert.AreEqual("a", releases[2].LaneId);
                Assert.AreEqual(43L, releases[2].ReadyMinute);
            }
            Assert.AreEqual("a", lanes[0].Id);
            Assert.AreEqual(90L, events[0].Minute);
            Assert.AreEqual("s", parts[0]);
        }

        [Test]
        public void MissingPartBlocksOnlyDependentLanes()
        {
            var releases = Calculate(Pallets, new[] {
                new Lane("B", new[] { "x", "y" }, 2), new Lane("A", new[] { "X" }, 0),
                new Lane("C", new[] { "x" }, 0) }, new[] { new Delivery("x", 0) }).Releases;
            Assert.AreEqual("C", releases[0].LaneId);
            Assert.AreEqual(0L, releases[0].ReadyMinute);
            Assert.AreEqual("A", releases[1].LaneId);
            Assert.IsNull(releases[1].ReadyMinute);
            Assert.AreEqual("B", releases[2].LaneId);
            Assert.IsNull(releases[2].ReadyMinute);
        }

        [Test]
        public void CargoGatePrecedesOperation()
        {
            var unknown = Calculate(null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Status);
            Assert.IsNull(unknown.Releases);
            var incompatible = Calculate(CargoFit.Feature.None, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatible.Status);
            Assert.IsNull(incompatible.Releases);
            Assert.AreEqual(CargoFit.Verdict.Unknown, Calculate((CargoFit.Feature)128, null, null).Status);
        }

        [Test]
        public void RejectsInvalidDefinitionsAndEvents()
        {
            var lane = new Lane("A", new[] { "x" }, 0);
            var lanes = new[] { lane };
            var empty = Array.Empty<Delivery>();
            Assert.Throws<ArgumentNullException>(() => Calculate(Pallets, null, empty));
            Assert.Throws<ArgumentNullException>(() => Calculate(Pallets, lanes, null));
            Assert.Throws<ArgumentException>(() => Calculate(Pallets, new[] { lane, lane }, empty));
            foreach (var invalid in new[] {
                new Lane(" ", new[] { "x" }, 0), new Lane("A", null, 0),
                new Lane("A", Array.Empty<string>(), 0), new Lane("A", new[] { "x", "x" }, 0),
                new Lane("A", new[] { "x", " " }, 0), new Lane("A", new[] { "x" }, -1) })
                Assert.Throws<ArgumentException>(() => Calculate(Pallets, new[] { invalid }, empty));
            Assert.Throws<ArgumentException>(() => Calculate(Pallets, lanes, new[] { new Delivery(null, 0) }));
            Assert.Throws<ArgumentException>(() => Calculate(Pallets, lanes, new[] { new Delivery("x", -1) }));
        }

        [Test]
        public void ChecksMinuteOverflow()
        {
            var lanes = new[] { new Lane("A", new[] { "x" }, 1) };
            var result = Calculate(Pallets, lanes, new[] { new Delivery("x", long.MaxValue - 1) });
            Assert.AreEqual(long.MaxValue, result.Releases[0].ReadyMinute);
            Assert.Throws<OverflowException>(() => Calculate(Pallets, lanes, new[] { new Delivery("x", long.MaxValue) }));
        }
    }
}
