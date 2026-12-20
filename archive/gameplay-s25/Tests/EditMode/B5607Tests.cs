using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.StandForkliftSlot;
using Feature = Game.Gameplay.CargoFit.Feature;
using Verdict = Game.Gameplay.CargoFit.Verdict;

namespace Game.Tests.EditMode
{
    // All example minutes and IDs are WORKING_VALUE.
    public class B5607Tests
    {
        private static Resource R(string id, params Window[] windows) => new Resource(id, windows);
        private static Resource[] Full() => new[] { R("X", new Window(0, long.MaxValue)) };

        [TestCase(1420, 1435, 15)]
        [TestCase(1435, 1435, 0)]
        [TestCase(1436, 1436, 0)]
        public void ContinuousAcrossMidnight(long arrival, long start, long wait)
        {
            var lifts = new[] { R("L", new Window(1440, 1456), new Window(1400, 1440),
                new Window(1410, 1415)) };
            var crews = new[] { R("C", new Window(1435, 1450), new Window(1449, 1456)) };
            var result = Find(Feature.Pallets | Feature.Refrigeration, arrival, 20, lifts, crews);
            Assert.AreEqual(Verdict.Compatible, result.Verdict);
            Assert.AreEqual(Outcome.Found, result.Status);
            var slot = result.Result.Value;
            Assert.AreEqual((start, start + 20, wait), (slot.Start, slot.End, slot.Wait));
        }

        [Test]
        public void EarliestThenOrdinalAndRepeatable()
        {
            var windows = new[] { new Window(20, 40), new Window(0, 4) };
            var lifts = new[] { R("a", windows), R("Z", windows), R("A", new Window(25, 50)) };
            var teams = new[] { R("b", windows), R("B", windows) };
            var first = Find(Feature.Pallets, 1, 5, lifts, teams);
            var slot = first.Result.Value;
            Assert.AreEqual(("Z", "B", 20L, 25L, 19L),
                (slot.ForkliftId, slot.CrewId, slot.Start, slot.End, slot.Wait));
            Assert.AreEqual(first, Find(Feature.Pallets, 1, 5, lifts, teams));
            Assert.AreEqual(("a", "b", 20L), (lifts[0].Id, teams[0].Id, windows[0].Start));
        }

        [TestCase(0)]
        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        [TestCase(4)]
        public void CannotCombineInterruptedOrDifferentResources(int scenario)
        {
            var lifts = new[] { R("L", new Window(0, 5), new Window(6, 10)) };
            var teams = Full();
            if (scenario == 1) lifts = new[] { R("L", new Window(0, 5)), R("M", new Window(5, 10)) };
            if (scenario == 2) teams = new[] { R("C", new Window(10, 20)) };
            if (scenario == 3) teams = new Resource[0];
            if (scenario == 4) lifts = new[] { R("L") };
            var result = Find(Feature.Pallets, 0, 6, lifts, teams);
            Assert.AreEqual(Outcome.NoSlot, result.Status);
            Assert.IsNull(result.Result);
        }

        [TestCase(null, Verdict.Unknown)]
        [TestCase((Feature)8, Verdict.Unknown)]
        [TestCase(Feature.None, Verdict.Incompatible)]
        [TestCase(Feature.LooseBulk, Verdict.Incompatible)]
        public void CargoFirst(Feature? declared, Verdict expected)
        {
            var result = Find(declared, -1, 0, null, null);
            Assert.AreEqual(expected, result.Verdict);
            Assert.IsNull(result.Status);
            Assert.IsNull(result.Result);
        }

        [TestCase(-1L, 1L)]
        [TestCase(0L, 0L)]
        [TestCase(0L, -1L)]
        [TestCase(long.MaxValue, 1L)]
        public void InvalidTime(long arrival, long duration)
        {
            var result = Find(Feature.Pallets, arrival, duration, Full(), Full());
            Assert.AreEqual(Outcome.InvalidData, result.Status);
            Assert.IsNull(result.Result);
        }

        [Test]
        public void ValidateEntireInputBeforeSelecting()
        {
            foreach (var bad in new Resource[][] {
                null, new[] { R(null) }, new[] { R(" ") }, new[] { new Resource("A", null) },
                new[] { Full()[0], R("X") }, new[] { Full()[0], R("Y", new Window(-1, 2)) },
                new[] { R("Y", new Window(2, 2)) }, new[] { R("Y", new Window(2, 1)) } })
            {
                var result = Find(Feature.Pallets, 0, 1, Full(), bad);
                Assert.AreEqual(Outcome.InvalidData, result.Status);
                Assert.IsNull(result.Result);
            }
        }

        [Test]
        public void LastRepresentableMinute()
        {
            var late = new[] { R("L", new Window(long.MaxValue - 1, long.MaxValue)) };
            Assert.AreEqual(long.MaxValue, Find(Feature.Pallets, 0, 1, late, Full()).Result.Value.End);
            Assert.AreEqual(Outcome.NoSlot, Find(Feature.Pallets, 0, 2, late, Full()).Status);
        }
    }
}
