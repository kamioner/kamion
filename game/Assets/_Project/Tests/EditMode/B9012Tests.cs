using System;
using Game.Gameplay;
using NUnit.Framework;
using Demand = Game.Gameplay.GlazingRackReplacement.Demand;
using Spare = Game.Gameplay.GlazingRackReplacement.Spare;
using Spec = Game.Gameplay.GlazingRackReplacement.Spec;
using Status = Game.Gameplay.GlazingRackReplacement.Status;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: fictional Lomza pane IDs, millimetres, grams and simulation minutes.
    public sealed class B9012Tests
    {
        private static readonly Spec Pane1200 = new Spec(1200, 800, 6, "clear", 18000);
        private static readonly Spec Pane900 = new Spec(900, 600, 4, "lowe", 9000);

        private static Demand[] TypicalDamaged() => new[]
        {
            new Demand("LOM-01", 42, Pane1200),
            new Demand("LOM-04", 50, Pane900),
            new Demand("LOM-02", 40, Pane1200)
        };

        private static Spare[] TypicalSpares() => new[]
        {
            new Spare("ZAM-B", Pane1200),
            new Spare("ZAM-A", new Spec(1200, 800, 6, "clear", 18100)),
            new Spare("ZAM-C", new Spec(800, 1200, 6, "clear", 18000)),
            new Spare("ZAM-D", new Spec(900, 600, 8, "lowe", 9500)),
            new Spare("ZAM-E", new Spec(900, 600, 4, "clear", 9000)),
            new Spare("ZAM-F", new Spec(900, 600, 4, "lowe", 9100))
        };

        private static void AssertAssigned(GlazingRackReplacement.Result result,
            params (string DemandId, string SpareId, long Minute)[] expected)
        {
            Assert.AreEqual(expected.Length, result.Assigned.Count);
            for (int i = 0; i < expected.Length; i++)
            {
                Assert.AreEqual(expected[i].DemandId, result.Assigned[i].DemandId);
                Assert.AreEqual(expected[i].SpareId, result.Assigned[i].SpareId);
                Assert.AreEqual(expected[i].Minute, result.Assigned[i].Minute);
            }
        }

        private static void AssertEmpty(GlazingRackReplacement.Result result, Status status)
        {
            Assert.AreEqual(status, result.State);
            Assert.AreEqual(0, result.Assigned.Count);
            Assert.AreEqual(0, result.Shortages.Count);
            Assert.AreEqual(0, result.Unused.Count);
            Assert.AreEqual(0L, result.AssignedMassG);
        }

        [Test]
        public void TypicalMatchUsesOrientedSizeThicknessAndCoating()
        {
            var result = GlazingRackReplacement.Evaluate(TypicalDamaged(), TypicalSpares());
            Assert.AreEqual(Status.Complete, result.State);
            AssertAssigned(result, ("LOM-02", "ZAM-A", 40L), ("LOM-01", "ZAM-B", 42L),
                ("LOM-04", "ZAM-F", 50L));
            CollectionAssert.IsEmpty(result.Shortages);
            CollectionAssert.AreEqual(new[] { "ZAM-C", "ZAM-D", "ZAM-E" }, result.Unused);
            Assert.AreEqual(45200L, result.AssignedMassG);
        }

        [Test]
        public void TwoReportsCompetingForOneSpareLeaveTheLaterShortage()
        {
            var damaged = new[]
            {
                new Demand("LOM-03", 42, Pane1200),
                new Demand("LOM-01", 40, Pane1200)
            };
            var spares = new[] { new Spare("ZAM-1", Pane1200) };
            var result = GlazingRackReplacement.Evaluate(damaged, spares);
            Assert.AreEqual(Status.NoSolution, result.State);
            AssertAssigned(result, ("LOM-01", "ZAM-1", 40L));
            CollectionAssert.AreEqual(new[] { "LOM-03" }, result.Shortages);
            CollectionAssert.IsEmpty(result.Unused);
            Assert.AreEqual(18000L, result.AssignedMassG);

            var sameMinute = GlazingRackReplacement.Evaluate(
                new[] { new Demand("LOM-03", 40, Pane1200), new Demand("LOM-01", 40, Pane1200) },
                spares);
            Assert.AreEqual(Status.NoSolution, sameMinute.State);
            AssertAssigned(sameMinute, ("LOM-01", "ZAM-1", 40L));
            CollectionAssert.AreEqual(new[] { "LOM-03" }, sameMinute.Shortages);
        }

        [Test]
        public void RotationThicknessAndCoatingDoNotMatch()
        {
            var damaged = new[] { new Demand("LOM-01", 10, Pane1200) };
            var rotated = GlazingRackReplacement.Evaluate(damaged,
                new[] { new Spare("ZAM-C", new Spec(800, 1200, 6, "clear", 18000)) });
            Assert.AreEqual(Status.NoSolution, rotated.State);
            Assert.AreEqual(0, rotated.Assigned.Count);
            CollectionAssert.AreEqual(new[] { "LOM-01" }, rotated.Shortages);
            CollectionAssert.AreEqual(new[] { "ZAM-C" }, rotated.Unused);

            var thick = GlazingRackReplacement.Evaluate(
                new[] { new Demand("LOM-04", 10, Pane900) },
                new[] { new Spare("ZAM-D", new Spec(900, 600, 8, "lowe", 9500)) });
            Assert.AreEqual(Status.NoSolution, thick.State);
            CollectionAssert.AreEqual(new[] { "LOM-04" }, thick.Shortages);

            var coat = GlazingRackReplacement.Evaluate(
                new[] { new Demand("LOM-04", 10, Pane900) },
                new[] { new Spare("ZAM-E", new Spec(900, 600, 4, "clear", 9000)) });
            Assert.AreEqual(Status.NoSolution, coat.State);
            CollectionAssert.AreEqual(new[] { "ZAM-E" }, coat.Unused);
        }

        [Test]
        public void EmptyDemandIsCompleteAndEmptyStockReturnsEveryShortage()
        {
            var unused = GlazingRackReplacement.Evaluate(Array.Empty<Demand>(), TypicalSpares());
            Assert.AreEqual(Status.Complete, unused.State);
            Assert.AreEqual(0, unused.Assigned.Count);
            CollectionAssert.IsEmpty(unused.Shortages);
            CollectionAssert.AreEqual(
                new[] { "ZAM-A", "ZAM-B", "ZAM-C", "ZAM-D", "ZAM-E", "ZAM-F" }, unused.Unused);
            Assert.AreEqual(0L, unused.AssignedMassG);

            var none = GlazingRackReplacement.Evaluate(TypicalDamaged(), Array.Empty<Spare>());
            Assert.AreEqual(Status.NoSolution, none.State);
            Assert.AreEqual(0, none.Assigned.Count);
            CollectionAssert.AreEqual(new[] { "LOM-02", "LOM-01", "LOM-04" }, none.Shortages);
            CollectionAssert.IsEmpty(none.Unused);
        }

        [Test]
        public void InvalidInputNeverReturnsPartialAssignments()
        {
            var damaged = TypicalDamaged();
            var spares = TypicalSpares();
            AssertEmpty(GlazingRackReplacement.Evaluate(null, spares), Status.InvalidInput);
            AssertEmpty(GlazingRackReplacement.Evaluate(damaged, null), Status.InvalidInput);
            AssertEmpty(GlazingRackReplacement.Evaluate(
                new[] { new Demand("LOM-01", 1, Pane1200), new Demand("LOM-01", 2, Pane900) },
                spares), Status.InvalidInput);
            AssertEmpty(GlazingRackReplacement.Evaluate(damaged,
                new[] { new Spare("ZAM-A", Pane1200), new Spare("ZAM-A", Pane900) }),
                Status.InvalidInput);
            AssertEmpty(GlazingRackReplacement.Evaluate(
                new[] { new Demand("ZAM-A", 1, Pane1200) },
                new[] { new Spare("ZAM-A", Pane1200) }), Status.InvalidInput);
            AssertEmpty(GlazingRackReplacement.Evaluate(
                new[] { new Demand(" ", 1, Pane1200) }, spares), Status.InvalidInput);
            AssertEmpty(GlazingRackReplacement.Evaluate(
                new[] { new Demand(" LOM-01", 1, Pane1200) }, spares), Status.InvalidInput);
            AssertEmpty(GlazingRackReplacement.Evaluate(
                new[] { new Demand("LOM-01", -1, Pane1200) }, spares), Status.InvalidInput);
            AssertEmpty(GlazingRackReplacement.Evaluate(
                new[] { new Demand("LOM-01", 1, new Spec(0, 800, 6, "clear", 18000)) },
                spares), Status.InvalidInput);
            AssertEmpty(GlazingRackReplacement.Evaluate(damaged,
                new[] { new Spare("ZAM-A", new Spec(1200, 800, 6, "clear", 0)) }),
                Status.InvalidInput);
            AssertEmpty(GlazingRackReplacement.Evaluate(damaged,
                new[] { new Spare("ZAM-A", new Spec(1200, 800, 6, " clear", 18000)) }),
                Status.InvalidInput);
            AssertEmpty(GlazingRackReplacement.Evaluate(
                new[]
                {
                    new Demand("LOM-01", 1, new Spec(1200, 800, 6, "clear", 1)),
                    new Demand("LOM-02", 2, new Spec(900, 600, 4, "lowe", 1))
                },
                new[]
                {
                    new Spare("ZAM-A", new Spec(1200, 800, 6, "clear", long.MaxValue)),
                    new Spare("ZAM-B", new Spec(900, 600, 4, "lowe", 1))
                }), Status.InvalidInput);
        }

        [Test]
        public void RepeatKeepsEventOrderAndLeavesInputsUnchanged()
        {
            var damaged = TypicalDamaged();
            var spares = TypicalSpares();
            var damagedCopy = (Demand[])damaged.Clone();
            var spareCopy = (Spare[])spares.Clone();
            var first = GlazingRackReplacement.Evaluate(damaged, spares);
            var second = GlazingRackReplacement.Evaluate(damaged, spares);
            Assert.AreEqual(Status.Complete, first.State);
            Assert.AreEqual(first.State, second.State);
            AssertAssigned(first, ("LOM-02", "ZAM-A", 40L), ("LOM-01", "ZAM-B", 42L),
                ("LOM-04", "ZAM-F", 50L));
            AssertAssigned(second, ("LOM-02", "ZAM-A", 40L), ("LOM-01", "ZAM-B", 42L),
                ("LOM-04", "ZAM-F", 50L));
            Assert.AreEqual(first.AssignedMassG, second.AssignedMassG);
            CollectionAssert.AreEqual(first.Unused, second.Unused);
            CollectionAssert.AreEqual(damagedCopy, damaged);
            CollectionAssert.AreEqual(spareCopy, spares);
            Assert.AreEqual("LOM-01", damaged[0].Id);
            Assert.AreEqual("ZAM-B", spares[0].Id);
        }

        [Test]
        public void MaximumMassAndMinuteStayExactWhenTheyFit()
        {
            var result = GlazingRackReplacement.Evaluate(
                new[] { new Demand("z", long.MaxValue, new Spec(int.MaxValue, int.MaxValue, 1, "x", 1)) },
                new[] { new Spare("A", new Spec(int.MaxValue, int.MaxValue, 1, "x", long.MaxValue)) });
            Assert.AreEqual(Status.Complete, result.State);
            AssertAssigned(result, ("z", "A", long.MaxValue));
            Assert.AreEqual(long.MaxValue, result.AssignedMassG);
        }
    }
}
