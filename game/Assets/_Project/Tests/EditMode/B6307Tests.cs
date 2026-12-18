using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.FoldCrateCleanBay;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: all IDs and simulation minutes are synthetic.
    public class B6307Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void EarliestIntersectionWinsAcrossBays()
        {
            var result = Check(Pallets | CargoFit.Feature.Refrigeration, new[]
            {
                new Stay("c1", "A", false, 0, 40), new Stay("d1", "A", true, 30, 50),
                new Stay("d2", "B", true, 2, 14), new Stay("c2", "B", false, 7, 23)
            });
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
            Assert.AreEqual(Outcome.Conflict, result.Status);
            var pair = result.First.Value;
            Assert.AreEqual("B", pair.BayId);
            Assert.AreEqual("c2", pair.CleanId);
            Assert.AreEqual("d2", pair.DirtyId);
            Assert.AreEqual(7L, pair.FromMinute);
            Assert.AreEqual(14L, pair.UntilMinute);
        }

        [Test]
        public void TouchingIsClear()
        {
            var result = Check(Pallets, new[]
            {
                new Stay("c", "A", false, 0, 10), new Stay("d", "A", true, 10, 11)
            });
            Assert.AreEqual(Outcome.Clear, result.Status);
            Assert.IsNull(result.First);
        }

        [Test]
        public void SeparateBaysAndSameConditionAreClear()
        {
            var result = Check(Pallets, new[]
            {
                new Stay("c", "A", false, 0, 10), new Stay("C", "A", false, 0, 10),
                new Stay("d", "a", true, 0, 10), new Stay("D", "a", true, 0, 10)
            });
            Assert.AreEqual(Outcome.Clear, result.Status);
            Assert.IsNull(result.First);
            Assert.AreEqual(Outcome.Clear, Check(Pallets, new Stay[0]).Status);
        }

        [Test]
        public void OneMinuteAtUpperLimit()
        {
            const long end = long.MaxValue;
            var pair = Check(Pallets, new[]
            {
                new Stay("d", "A", true, 0, end), new Stay("c", "A", false, end - 1, end)
            }).First.Value;
            Assert.AreEqual(end - 1, pair.FromMinute);
            Assert.AreEqual(end, pair.UntilMinute);
        }

        [Test]
        public void OrdinalTieIsRepeatableAndLeavesInputUntouched()
        {
            var stays = new[]
            {
                new Stay("a", "A", false, 1, 10), new Stay("b", "A", true, 3, 5),
                new Stay("Z", "A", false, 0, 8), new Stay("Y", "A", true, 3, 9)
            };
            var copy = (Stay[])stays.Clone();
            var first = Check(Pallets, stays).First.Value;
            Assert.AreEqual("Z", first.CleanId);
            Assert.AreEqual("Y", first.DirtyId);
            Assert.AreEqual(first, Check(Pallets, stays).First.Value);
            CollectionAssert.AreEqual(copy, stays);
            System.Array.Reverse(copy);
            Assert.AreEqual(first, Check(Pallets, copy).First.Value);
        }

        [Test]
        public void InvalidEntrySupersedesEarlierConflict()
        {
            Assert.AreEqual(Outcome.InvalidData, Check(Pallets, null).Status);
            foreach (var bad in new[]
            {
                default(Stay), new Stay(" ", "A", true, 0, 1), new Stay("x", null, true, 0, 1),
                new Stay("x", "", true, 0, 1), new Stay("c", "B", true, 5, 6),
                new Stay("x", "A", true, long.MinValue, 1), new Stay("x", "A", true, 1, 1),
                new Stay("x", "A", true, 2, 1)
            })
            {
                var result = Check(Pallets, new[]
                {
                    new Stay("c", "A", false, 0, 3), new Stay("d", "A", true, 1, 4), bad
                });
                Assert.AreEqual(Outcome.InvalidData, result.Status);
                Assert.IsNull(result.First);
            }
        }

        [Test]
        public void CargoGateSuppressesOperation()
        {
            foreach (var declared in new CargoFit.Feature?[] { null, (CargoFit.Feature)9, CargoFit.Feature.None })
            {
                var result = Check(declared, new[]
                {
                    new Stay("c", "A", false, 0, 3), new Stay("d", "A", true, 1, 4)
                });
                Assert.AreEqual(declared == CargoFit.Feature.None
                    ? CargoFit.Verdict.Incompatible : CargoFit.Verdict.Unknown, result.Fit);
                Assert.IsNull(result.Status);
                Assert.IsNull(result.First);
            }
        }
    }
}
