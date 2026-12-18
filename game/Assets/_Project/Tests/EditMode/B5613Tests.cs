using System;
using Game.Gameplay;
using NUnit.Framework;
using Family = Game.Gameplay.StandEmptyNest.Family;
using Feature = Game.Gameplay.CargoFit.Feature;
using Verdict = Game.Gameplay.CargoFit.Verdict;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic frame dimensions and quantities.
    public class B5613Tests
    {
        [Test]
        public void FamiliesUseOrdinalOrderAndRepeatWithoutMutatingInput()
        {
            var input = new[] {
                new Family("a", 4, 100, 10, 2, 500),
                new Family("Z", 7, 300, 50, 9, 400)
            };
            var result = StandEmptyNest.Calculate(Feature.Pallets | Feature.Refrigeration, input);
            Assert.AreEqual(Verdict.Compatible, result.Verdict);
            Assert.AreEqual(2, result.Plans.Count);
            var z = result.Plans[0];
            Assert.AreEqual("Z", z.Id);
            Assert.AreEqual(3, z.StackCount);
            Assert.AreEqual((3, 400), z.StackAt(0));
            Assert.AreEqual((3, 400), z.StackAt(1));
            Assert.AreEqual((1, 300), z.StackAt(2));
            var a = result.Plans[1];
            Assert.AreEqual("a", a.Id);
            Assert.AreEqual(2, a.StackCount);
            Assert.AreEqual((2, 110), a.StackAt(1));
            var again = StandEmptyNest.Calculate(Feature.Pallets, input).Plans;
            for (int i = 0; i < again.Count; ++i)
            {
                Assert.AreEqual(result.Plans[i].Id, again[i].Id);
                Assert.AreEqual(result.Plans[i].StackCount, again[i].StackCount);
                for (int j = 0; j < again[i].StackCount; ++j)
                    Assert.AreEqual(result.Plans[i].StackAt(j), again[i].StackAt(j));
            }
            Assert.AreEqual("a", input[0].Id);
            Assert.AreEqual("Z", input[1].Id);
        }

        [Test]
        public void OversizeRejectsEntirePlan()
        {
            var result = StandEmptyNest.Calculate(Feature.Pallets, new[] {
                new Family("A", 1, 100, 1, 1, 100),
                new Family("B", 1, 101, 1, 1, 100)
            });
            Assert.AreEqual(Verdict.Compatible, result.Verdict);
            Assert.IsNull(result.Plans);
        }

        [TestCase(null, Verdict.Unknown)]
        [TestCase((Feature)8, Verdict.Unknown)]
        [TestCase(Feature.None, Verdict.Incompatible)]
        [TestCase(Feature.LooseBulk, Verdict.Incompatible)]
        public void CargoFirst(Feature? declared, Verdict expected)
        {
            var result = StandEmptyNest.Calculate(declared, null);
            Assert.AreEqual(expected, result.Verdict);
            Assert.IsNull(result.Plans);
        }

        [TestCase(null, 1, 1, 1, 1, 1)]
        [TestCase(" ", 1, 1, 1, 1, 1)]
        [TestCase("A", 1, 1, 1, 1, 1)]
        [TestCase("B", 0, 1, 1, 1, 1)]
        [TestCase("B", 1, 0, 1, 1, 1)]
        [TestCase("B", 1, 1, 0, 1, 1)]
        [TestCase("B", 1, 1, -1, 1, 1)]
        [TestCase("B", 1, 1, 1, 0, 1)]
        [TestCase("B", 1, 1, 1, 1, 0)]
        public void InvalidEvenAfterOversize(string id, int n, int first, int step, int limit, int height)
        {
            Assert.Catch<ArgumentException>(() => StandEmptyNest.Calculate(Feature.Pallets, new[] {
                new Family("A", 1, 2, 1, 1, 1),
                new Family(id, n, first, step, limit, height)
            }));
        }

        [Test]
        public void NullIsInvalidAndEmptyNeedsNoStacks()
        {
            Assert.Throws<ArgumentNullException>(() => StandEmptyNest.Calculate(Feature.Pallets, null));
            Assert.IsEmpty(StandEmptyNest.Calculate(Feature.Pallets, Array.Empty<Family>()).Plans);
        }

        [Test]
        public void MaximumCountsAndExactClearanceDoNotWrap()
        {
            const int max = int.MaxValue;
            var plans = StandEmptyNest.Calculate(Feature.Pallets, new[] {
                new Family("A", max, 1, 1, max, max),
                new Family("B", max, max, max, max, max)
            }).Plans;
            Assert.AreEqual((max, max), plans[0].StackAt(0));
            Assert.AreEqual(max, plans[1].StackCount);
            Assert.AreEqual((1, max), plans[1].StackAt(max - 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => plans[0].StackAt(-1));
            Assert.Throws<ArgumentOutOfRangeException>(() => plans[1].StackAt(max));
        }
    }
}
