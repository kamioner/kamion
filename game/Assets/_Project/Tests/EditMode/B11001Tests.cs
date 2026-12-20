using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.PuppetBoxSpan;

namespace Game.Tests.EditMode
{
    public class B11001Tests
    {
        // WORKING_VALUE: fictional festival fixtures, dimensions in mm.
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        static readonly (string, int, int)[] Boxes = { ("B", 100, 200) };
        static readonly (string, string, int)[] Shows = { ("S", "B", 1) };
        static readonly (string, string, int, bool)[] Empty = Array.Empty<(string, string, int, bool)>();

        [Test]
        public void PreservesShowOrderAndSeparatesSurplusFromRejects()
        {
            var plan = Plan(Pallets, new[] { ("B", 100, 200), ("C", 201, 300) },
                new[] { ("Z", "B", 2), ("A", "C", 2) },
                new[] { ("z", "Z", 150, false), ("x", "Z", 99, false),
                    ("q", "A", 201, false), ("a", "Z", 100, false),
                    ("d", "Z", 150, true), ("Z", "Z", 120, false),
                    ("c", "Z", 201, false), ("b", "Z", 210, true) });
            Assert.AreEqual(CargoFit.Verdict.Compatible, plan.Status);
            Assert.AreEqual(2, plan.Results.Count);
            var first = plan.Results[0];
            Assert.AreEqual("Z", first.ShowId);
            CollectionAssert.AreEqual(new[] { "Z", "a" }, first.Selected);
            CollectionAssert.AreEqual(new[] { "b", "c", "d", "x" }, first.Rejected);
            Assert.AreEqual(0, first.Missing);
            var second = plan.Results[1];
            Assert.AreEqual("A", second.ShowId);
            CollectionAssert.AreEqual(new[] { "q" }, second.Selected);
            Assert.IsEmpty(second.Rejected);
            Assert.AreEqual(1, second.Missing);
        }

        [Test]
        public void UpperLimitCoversDemand()
        {
            var row = Plan(Pallets, Boxes, Shows, new[] { ("p", "S", 200, false) }).Results[0];
            CollectionAssert.AreEqual(new[] { "p" }, row.Selected);
            Assert.IsEmpty(row.Rejected);
            Assert.AreEqual(0, row.Missing);
        }

        [Test]
        public void MaximumValuesAndPointSpan()
        {
            var row = Plan(Pallets, new[] { ("B", int.MaxValue, int.MaxValue) },
                new[] { ("S", "B", int.MaxValue) },
                new[] { ("p", "S", int.MaxValue, false) }).Results[0];
            Assert.AreEqual(int.MaxValue - 1, row.Missing);
        }

        [Test]
        public void UnknownSkipsInput()
        {
            var plan = Plan(null, null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, plan.Status);
            Assert.IsNull(plan.Results);
        }

        [Test]
        public void IncompatibleSkipsInput()
        {
            var plan = Plan(CargoFit.Feature.None, null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, plan.Status);
            Assert.IsNull(plan.Results);
        }

        [Test]
        public void RejectsBadRangesIdsAndReferences()
        {
            Assert.Throws<ArgumentNullException>(() => Plan(Pallets, null, Shows, Empty));
            Assert.Throws<ArgumentException>(() => Plan(Pallets, new[] { ("B", 2, 1) }, Shows, Empty));
            Assert.Throws<ArgumentException>(() => Plan(Pallets, new[] { Boxes[0], Boxes[0] }, Shows, Empty));
            Assert.Throws<ArgumentException>(() => Plan(Pallets, Boxes, new[] { Shows[0], Shows[0] }, Empty));
            Assert.Throws<ArgumentException>(() => Plan(Pallets, Boxes, new[] { ("S", "X", 1) }, Empty));
            Assert.Throws<ArgumentException>(() => Plan(Pallets, Boxes, new[] { ("S", "B", -1) }, Empty));
            Assert.Throws<ArgumentException>(() => Plan(Pallets, Boxes, Shows, new[] { (" ", "S", 1, false) }));
            Assert.Throws<ArgumentException>(() => Plan(Pallets, Boxes, Shows, new[] { ("p", "X", 1, false) }));
            Assert.Throws<ArgumentException>(() => Plan(Pallets, Boxes, Shows, new[] { ("p", "S", 0, true) }));
            var p = ("p", "S", 120, false);
            Assert.Throws<ArgumentException>(() => Plan(Pallets, Boxes, Shows, new[] { p, p }));
        }

        [Test]
        public void RepeatableWithoutSortingInput()
        {
            var items = new[] { ("z", "S", 99, false), ("b", "S", 120, false), ("a", "S", 130, false) };
            var snapshot = items.Clone();
            var first = Plan(Pallets, Boxes, Shows, items).Results[0];
            var second = Plan(Pallets, Boxes, Shows, items).Results[0];
            CollectionAssert.AreEqual((Array)snapshot, items);
            CollectionAssert.AreEqual(first.Selected, second.Selected);
            CollectionAssert.AreEqual(first.Rejected, second.Rejected);
            Assert.AreEqual(first.Missing, second.Missing);
        }
    }
}
