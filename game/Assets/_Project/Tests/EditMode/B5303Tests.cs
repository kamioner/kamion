using System;
using Game.Gameplay;
using NUnit.Framework;
using P = Game.Gameplay.LoomRack.Piece;
using F = Game.Gameplay.CargoFit.Feature;
using V = Game.Gameplay.CargoFit.Verdict;

namespace Game.Tests
{
    // WORKING_VALUE: synthetic lengths in millimetres.
    public class B5303Tests
    {
        [Test]
        public void LongestFirstUsesShortestFitAndPreservesInputs()
        {
            var shafts = new[] { new P("s", 2), new P("l", 6) };
            var rack = new[] { new P("extra", 9), new P("short", 3), new P("exact", 6) };
            var first = LoomRack.Assign(F.Pallets | F.LooseBulk, shafts, rack);
            Assert.AreEqual(V.Compatible, first.Status);
            Assert.IsTrue(first.Result.Complete);
            CollectionAssert.AreEqual(new[] { ("l", "exact"), ("s", "short") }, first.Result.Assignments);
            CollectionAssert.AreEqual(first.Result.Assignments, LoomRack.Assign(F.Pallets, shafts, rack).Result.Assignments);
            CollectionAssert.AreEqual(new[] { new P("s", 2), new P("l", 6) }, shafts);
            CollectionAssert.AreEqual(new[] { new P("extra", 9), new P("short", 3), new P("exact", 6) }, rack);
        }

        [Test]
        public void BothTiesUseOrdinalIds()
        {
            var plan = LoomRack.Assign(F.Pallets, new[] { new P("a", 5), new P("Z", 5) },
                new[] { new P("p2", 5), new P("p10", 5) }).Result;
            CollectionAssert.AreEqual(new[] { ("Z", "p10"), ("a", "p2") }, plan.Assignments);
        }

        [Test]
        public void SpareLengthCannotBeShared()
        {
            var plan = LoomRack.Assign(F.Pallets, new[] { new P("b", 4), new P("a", 4) },
                new[] { new P("p", 8) }).Result;
            Assert.IsFalse(plan.Complete);
            CollectionAssert.AreEqual(new[] { ("a", "p") }, plan.Assignments);
            CollectionAssert.AreEqual(new[] { "b" }, plan.Unshipped);
        }

        [Test]
        public void OversizeDoesNotBlockSmallerShaft()
        {
            var plan = LoomRack.Assign(F.Pallets, new[] { new P("s", 1), new P("m", 3), new P("l", int.MaxValue) },
                new[] { new P("p", 2) }).Result;
            CollectionAssert.AreEqual(new[] { "l", "m" }, plan.Unshipped);
            CollectionAssert.AreEqual(new[] { ("s", "p") }, plan.Assignments);
        }

        [Test]
        public void EmptyRackIsValid()
        {
            var plan = LoomRack.Assign(F.Pallets, new[] { new P("x", 1) }, Array.Empty<P>()).Result;
            Assert.IsEmpty(plan.Assignments);
            CollectionAssert.AreEqual(new[] { "x" }, plan.Unshipped);
        }

        [Test]
        public void NoLengthTotalsCanOverflow()
        {
            var plan = LoomRack.Assign(F.Pallets, new[] { new P("x", int.MaxValue), new P("y", 1) },
                new[] { new P("p", 1), new P("q", int.MaxValue) }).Result;
            Assert.IsTrue(plan.Complete);
        }

        [Test]
        public void GatePrecedesValidation()
        {
            var unknown = LoomRack.Assign(null, null, null);
            Assert.AreEqual(V.Unknown, unknown.Status);
            Assert.IsNull(unknown.Result);
            var rejected = LoomRack.Assign(F.None, null, null);
            Assert.AreEqual(V.Incompatible, rejected.Status);
            Assert.IsNull(rejected.Result);
        }

        [Test]
        public void InvalidDefinitionsThrow()
        {
            var empty = Array.Empty<P>();
            var duplicate = new[] { new P("x", 1), new P("x", 2) };
            Assert.Throws<ArgumentNullException>(() => LoomRack.Assign(F.Pallets, null, empty));
            Assert.Throws<ArgumentNullException>(() => LoomRack.Assign(F.Pallets, empty, null));
            Assert.Throws<ArgumentException>(() => LoomRack.Assign(F.Pallets, duplicate, empty));
            Assert.Throws<ArgumentException>(() => LoomRack.Assign(F.Pallets, empty, duplicate));
            Assert.Throws<ArgumentException>(() => LoomRack.Assign(F.Pallets, new[] { default(P) }, empty));
            Assert.Throws<ArgumentException>(() => LoomRack.Assign(F.Pallets, empty, new[] { new P(" ", 1) }));
            Assert.Throws<ArgumentOutOfRangeException>(() => LoomRack.Assign(F.Pallets, new[] { new P("x", 0) }, empty));
            Assert.Throws<ArgumentOutOfRangeException>(() => LoomRack.Assign(F.Pallets, empty, new[] { new P("p", -1) }));
        }
    }
}
