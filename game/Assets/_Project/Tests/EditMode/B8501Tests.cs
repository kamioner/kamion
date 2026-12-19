using System;
using Game.Gameplay;
using NUnit.Framework;
using S = Game.Gameplay.RailExpoLine.Segment;
using O = Game.Gameplay.RailExpoLine.Outcome;
using F = Game.Gameplay.CargoFit.Feature;

namespace Game.Tests.EditMode
{
    // Fictional layout and lengths: WORKING_VALUE.
    public class B8501Tests
    {
        private const F Pallets = F.Pallets;

        [Test]
        public void ShortestThenOrdinalAfterSharedPrefix()
        {
            var data = new[] {
                new S("start", "A", "B", 2), new S("a", "B", "D", 5),
                new S("Z", "B", "C", 3), new S("tail", "C", "D", 2),
                new S("direct", "A", "D", 8), new S("reverse", "D", "A", 1)
            };
            var copy = (S[])data.Clone();
            for (int i = 0; i < 3; i++)
            {
                var r = RailExpoLine.Select(Pallets | F.LooseBulk, "A", "D", data);
                Assert.AreEqual(CargoFit.Verdict.Compatible, r.Fit);
                Assert.AreEqual(O.Success, r.Status);
                Assert.AreEqual(7L, r.TotalMm);
                CollectionAssert.AreEqual(new[] { "start", "Z", "tail" }, r.Ids);
                CollectionAssert.AreEqual(copy, data);
                if (i == 1)
                {
                    Array.Reverse(data);
                    Array.Reverse(copy);
                }
            }
        }

        [Test]
        public void CycleWithoutDirectedExit()
        {
            var r = RailExpoLine.Select(Pallets, "A", "D", new[] {
                new S("1", "A", "B", 1), new S("2", "B", "A", 1),
                new S("3", "D", "B", 1), new S("4", "b", "D", 1)
            });
            Assert.AreEqual(O.Unreachable, r.Status);
            Assert.IsNull(r.Ids);
            Assert.IsNull(r.TotalMm);
        }

        [Test]
        public void CheckFitFirst()
        {
            foreach (F? f in new F?[] { null, (F)8, F.None, F.Refrigeration })
            {
                var r = RailExpoLine.Select(f, null, null, null);
                Assert.AreEqual(f == F.None || f == F.Refrigeration ?
                    CargoFit.Verdict.Incompatible : CargoFit.Verdict.Unknown, r.Fit);
                Assert.AreEqual(O.Blocked, r.Status);
                Assert.IsNull(r.Ids);
                Assert.IsNull(r.TotalMm);
            }
        }

        [Test]
        public void RejectInvalidDefinitionsEvenOutsidePath()
        {
            var valid = new S("x", "A", "B", 1);
            foreach (var bad in new[] {
                new S("x", "C", "D", 2), new S(" ", "C", "D", 1),
                new S("y", null, "D", 1), new S("y", "C", "", 1),
                new S("y", "C", "D", 0), new S("y", "C", "D", -1)
            })
            {
                var r = RailExpoLine.Select(Pallets, "A", "B", new[] { valid, bad });
                Assert.AreEqual(O.InvalidData, r.Status);
                Assert.IsNull(r.Ids);
                Assert.IsNull(r.TotalMm);
            }
            Assert.AreEqual(O.InvalidData, RailExpoLine.Select(Pallets, "A", "B", null).Status);
            Assert.AreEqual(O.InvalidData, RailExpoLine.Select(Pallets, " ", "B", new[] { valid }).Status);
            Assert.AreEqual(O.InvalidData, RailExpoLine.Select(Pallets, "A", null, new[] { valid }).Status);
        }

        [Test]
        public void ExactLimitAndOverflowingAlternative()
        {
            var first = new S("a", "A", "B", long.MaxValue);
            var last = new S("b", "B", "C", 1);
            var r = RailExpoLine.Select(Pallets, "A", "C", new[] { first, last });
            Assert.AreEqual(O.Overflow, r.Status);
            Assert.IsNull(r.TotalMm);
            Assert.IsNull(r.Ids);
            r = RailExpoLine.Select(Pallets, "A", "C",
                new[] { first, last, new S("c", "A", "C", long.MaxValue) });
            Assert.AreEqual(O.Success, r.Status);
            Assert.AreEqual(long.MaxValue, r.TotalMm);
            CollectionAssert.AreEqual(new[] { "c" }, r.Ids);
        }

        [Test]
        public void EmptyLayout()
        {
            var r = RailExpoLine.Select(Pallets, "A", "A", Array.Empty<S>());
            Assert.AreEqual(O.Success, r.Status);
            Assert.AreEqual(0L, r.TotalMm);
            Assert.IsEmpty(r.Ids);
            Assert.AreEqual(O.Unreachable, RailExpoLine.Select(Pallets, "A", "B", Array.Empty<S>()).Status);
        }
    }
}
