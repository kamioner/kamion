using System;
using Game.Gameplay;
using NUnit.Framework;
using Kind = Game.Gameplay.GlazingRackNest.Kind;
using Rack = Game.Gameplay.GlazingRackNest.Rack;
using Status = Game.Gameplay.GlazingRackNest.Status;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: fictional Lomza rack kinds, nest lengths in mm and return minutes.
    public sealed class B9013Tests
    {
        private const long RowMm = 8000;

        private static Kind[] TypicalKinds() => new[]
        {
            new Kind("B-wysoki", 1650, 55, 3),
            new Kind("A-niski", 2100, 75, 4)
        };

        private static Rack[] TypicalRacks() => new[]
        {
            new Rack("R-b1", "B-wysoki", 12),
            new Rack("R-a1", "A-niski", 18),
            new Rack("R-a3", "A-niski", 24),
            new Rack("R-a2", "A-niski", 24),
            new Rack("R-a4", "A-niski", 30),
            new Rack("R-a5", "A-niski", 36),
            new Rack("R-b2", "B-wysoki", 40),
            new Rack("R-b3", "B-wysoki", 44),
            new Rack("R-b4", "B-wysoki", 48)
        };

        private static void AssertNested(GlazingRackNest.Result result, long totalMm)
        {
            Assert.AreEqual(Status.Nested, result.State);
            Assert.AreEqual(totalMm, result.TotalLengthMm);
        }

        private static void AssertEmpty(GlazingRackNest.Result result, Status status)
        {
            Assert.AreEqual(status, result.State);
            Assert.AreEqual(0, result.Groups.Count);
            Assert.AreEqual(0, result.TotalLengthMm);
        }

        [Test]
        public void TypicalReturnNestsByKindAndKeepsFirstSeenOrder()
        {
            var result = GlazingRackNest.Evaluate(RowMm, TypicalKinds(), TypicalRacks());
            AssertNested(result, 7835);
            Assert.AreEqual(2, result.Groups.Count);

            Assert.AreEqual("B-wysoki", result.Groups[0].KindId);
            Assert.AreEqual(3410, result.Groups[0].LengthMm);
            Assert.AreEqual(2, result.Groups[0].Stacks.Count);
            CollectionAssert.AreEqual(new[] { "R-b1", "R-b2", "R-b3" }, result.Groups[0].Stacks[0].RackIds);
            Assert.AreEqual(3, result.Groups[0].Stacks[0].Count);
            Assert.AreEqual(1760, result.Groups[0].Stacks[0].LengthMm);
            CollectionAssert.AreEqual(new[] { "R-b4" }, result.Groups[0].Stacks[1].RackIds);
            Assert.AreEqual(1650, result.Groups[0].Stacks[1].LengthMm);

            Assert.AreEqual("A-niski", result.Groups[1].KindId);
            Assert.AreEqual(4425, result.Groups[1].LengthMm);
            Assert.AreEqual(2, result.Groups[1].Stacks.Count);
            CollectionAssert.AreEqual(new[] { "R-a1", "R-a2", "R-a3", "R-a4" }, result.Groups[1].Stacks[0].RackIds);
            Assert.AreEqual(4, result.Groups[1].Stacks[0].Count);
            Assert.AreEqual(2325, result.Groups[1].Stacks[0].LengthMm);
            CollectionAssert.AreEqual(new[] { "R-a5" }, result.Groups[1].Stacks[1].RackIds);
            Assert.AreEqual(2100, result.Groups[1].Stacks[1].LengthMm);
        }

        [Test]
        public void OneRackOverLimitStartsANewStack()
        {
            var kinds = new[] { new Kind("A-niski", 2100, 75, 4) };
            var four = new[]
            {
                new Rack("R-a1", "A-niski", 1),
                new Rack("R-a2", "A-niski", 2),
                new Rack("R-a3", "A-niski", 3),
                new Rack("R-a4", "A-niski", 4)
            };
            var exact = GlazingRackNest.Evaluate(RowMm, kinds, four);
            AssertNested(exact, 2325);
            Assert.AreEqual(1, exact.Groups[0].Stacks.Count);
            Assert.AreEqual(4, exact.Groups[0].Stacks[0].Count);

            var five = new Rack[5];
            Array.Copy(four, five, 4);
            five[4] = new Rack("R-a5", "A-niski", 5);
            var over = GlazingRackNest.Evaluate(RowMm, kinds, five);
            AssertNested(over, 4425);
            Assert.AreEqual(2, over.Groups[0].Stacks.Count);
            CollectionAssert.AreEqual(new[] { "R-a1", "R-a2", "R-a3", "R-a4" }, over.Groups[0].Stacks[0].RackIds);
            CollectionAssert.AreEqual(new[] { "R-a5" }, over.Groups[0].Stacks[1].RackIds);
            Assert.AreEqual(2100, over.Groups[0].Stacks[1].LengthMm);

            var singles = GlazingRackNest.Evaluate(RowMm,
                new[] { new Kind("A-niski", 2100, 75, 1) },
                new[] { new Rack("R-a1", "A-niski", 1), new Rack("R-a2", "A-niski", 2) });
            AssertNested(singles, 4200);
            Assert.AreEqual(2, singles.Groups[0].Stacks.Count);
        }

        [Test]
        public void ExactRowFitsAndLongerNestIsNoSolution()
        {
            var kinds = TypicalKinds();
            var racks = TypicalRacks();
            AssertNested(GlazingRackNest.Evaluate(7835, kinds, racks), 7835);

            var over = GlazingRackNest.Evaluate(7834, kinds, racks);
            Assert.AreEqual(Status.NoSolution, over.State);
            Assert.AreEqual(7835, over.TotalLengthMm);
            Assert.AreEqual(2, over.Groups.Count);

            var empty = GlazingRackNest.Evaluate(0, kinds, Array.Empty<Rack>());
            AssertNested(empty, 0);
            Assert.AreEqual(0, empty.Groups.Count);
        }

        [Test]
        public void InvalidInputNeverReturnsPartialGroups()
        {
            var kinds = TypicalKinds();
            var racks = TypicalRacks();
            AssertEmpty(GlazingRackNest.Evaluate(-1, kinds, racks), Status.InvalidInput);
            AssertEmpty(GlazingRackNest.Evaluate(RowMm, null, racks), Status.InvalidInput);
            AssertEmpty(GlazingRackNest.Evaluate(RowMm, kinds, null), Status.InvalidInput);
            AssertEmpty(GlazingRackNest.Evaluate(RowMm,
                new[] { kinds[0], kinds[0] }, racks), Status.InvalidInput);
            AssertEmpty(GlazingRackNest.Evaluate(RowMm,
                new[] { new Kind(" ", 1650, 55, 3) }, racks), Status.InvalidInput);
            AssertEmpty(GlazingRackNest.Evaluate(RowMm,
                new[] { new Kind(" B-wysoki", 1650, 55, 3) }, racks), Status.InvalidInput);
            AssertEmpty(GlazingRackNest.Evaluate(RowMm,
                new[] { new Kind("B-wysoki", 0, 55, 3) }, Array.Empty<Rack>()), Status.InvalidInput);
            AssertEmpty(GlazingRackNest.Evaluate(RowMm,
                new[] { new Kind("B-wysoki", 1650, 0, 3) }, Array.Empty<Rack>()), Status.InvalidInput);
            AssertEmpty(GlazingRackNest.Evaluate(RowMm,
                new[] { new Kind("B-wysoki", 1650, 1651, 3) }, Array.Empty<Rack>()), Status.InvalidInput);
            AssertEmpty(GlazingRackNest.Evaluate(RowMm,
                new[] { new Kind("B-wysoki", 1650, 55, 0) }, Array.Empty<Rack>()), Status.InvalidInput);
            AssertEmpty(GlazingRackNest.Evaluate(RowMm, kinds,
                new[] { racks[0], racks[0] }), Status.InvalidInput);
            AssertEmpty(GlazingRackNest.Evaluate(RowMm, kinds,
                new[] { new Rack("R-b1", "brak", 12) }), Status.InvalidInput);
            AssertEmpty(GlazingRackNest.Evaluate(RowMm, kinds,
                new[] { new Rack(" ", "B-wysoki", 12) }), Status.InvalidInput);
            AssertEmpty(GlazingRackNest.Evaluate(RowMm, kinds,
                new[] { new Rack("R-b1", "B-wysoki", -1) }), Status.InvalidInput);
            AssertEmpty(GlazingRackNest.Evaluate(RowMm, kinds,
                new[] { new Rack("R-b2", "B-wysoki", 13), new Rack("R-b1", "B-wysoki", 12) }),
                Status.InvalidInput);
        }

        [Test]
        public void RepeatKeepsEventOrderAndLeavesInputsUnchanged()
        {
            var kinds = TypicalKinds();
            var racks = TypicalRacks();
            var kindCopy = (Kind[])kinds.Clone();
            var rackCopy = (Rack[])racks.Clone();
            var first = GlazingRackNest.Evaluate(RowMm, kinds, racks);
            var second = GlazingRackNest.Evaluate(RowMm, kinds, racks);
            AssertNested(first, 7835);
            AssertNested(second, 7835);
            Assert.AreEqual(first.Groups[0].KindId, second.Groups[0].KindId);
            CollectionAssert.AreEqual(first.Groups[1].Stacks[0].RackIds, second.Groups[1].Stacks[0].RackIds);
            CollectionAssert.AreEqual(kindCopy, kinds);
            CollectionAssert.AreEqual(rackCopy, racks);
            Assert.AreEqual("B-wysoki", kinds[0].Id);
            Assert.AreEqual("R-a3", racks[2].Id);
            Assert.AreEqual(24L, racks[2].Minute);
        }

        [Test]
        public void SameMinuteUsesOrdinalIdAndMaximumMinuteStaysExact()
        {
            var kinds = new[] { new Kind("Z", 100, 10, 2), new Kind("a", 80, 8, 2) };
            var racks = new[]
            {
                new Rack("z-2", "Z", 7),
                new Rack("a-1", "a", 7),
                new Rack("z-1", "Z", 7)
            };
            var result = GlazingRackNest.Evaluate(1000, kinds, racks);
            AssertNested(result, 190);
            Assert.AreEqual("a", result.Groups[0].KindId);
            CollectionAssert.AreEqual(new[] { "a-1" }, result.Groups[0].Stacks[0].RackIds);
            Assert.AreEqual("Z", result.Groups[1].KindId);
            CollectionAssert.AreEqual(new[] { "z-1", "z-2" }, result.Groups[1].Stacks[0].RackIds);
            Assert.AreEqual(110, result.Groups[1].Stacks[0].LengthMm);

            var late = GlazingRackNest.Evaluate(long.MaxValue,
                new[] { new Kind("Z", int.MaxValue, 1, 2) },
                new[] { new Rack("z", "Z", long.MaxValue) });
            AssertNested(late, int.MaxValue);
        }
    }
}
