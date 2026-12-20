using System;
using System.Linq;
using Game.Gameplay;
using NUnit.Framework;
using P = Game.Gameplay.PressDropOrder.Pallet;
using F = Game.Gameplay.CargoFit.Feature;
using V = Game.Gameplay.CargoFit.Verdict;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic routes and pallet IDs.
    public class B6406Tests
    {
        private static readonly string[] Route = { "Z", "A", "B" };

        [Test]
        public void ReconsidersNewlyExposedIdsAndKeepsStopOrder()
        {
            var rows = new[]
            {
                new[] { new P("a", "Z"), new P("0", "A") },
                Array.Empty<P>(),
                new[] { new P("X", "Z"), new P("1", "Z"), new P("2", "B") }
            };
            var result = PressDropOrder.Plan(F.Pallets | F.LooseBulk, Route, rows);
            Assert.AreEqual(V.Compatible, result.Fit);
            Assert.IsTrue(result.Operation.Complete);
            Assert.IsNull(result.Operation.BlockedRecipientId);
            Assert.AreEqual(0, result.Operation.BlockerIds.Count);
            CollectionAssert.AreEqual(new[] { "X", "1", "a", "0", "2" },
                result.Operation.Removed.Select(p => p.Id));
        }

        [Test]
        public void RepeatedRecipientBehindForeignPalletStopsFurtherDrops()
        {
            var rows = new[]
            {
                new[] { new P("z", "Z"), new P("a", "A"), new P("x", "B"),
                    new P("b", "A"), new P("tail", "B") },
                new[] { new P("Y", "B"), new P("X", "B"), new P("c", "A") },
                new[] { new P("d", "A") }
            };
            var result = PressDropOrder.Plan(F.Pallets, Route, rows).Operation;
            Assert.IsFalse(result.Complete);
            Assert.AreEqual("A", result.BlockedRecipientId);
            CollectionAssert.AreEqual(new[] { "z", "a", "d" }, result.Removed.Select(p => p.Id));
            CollectionAssert.AreEqual(new[] { "X", "Y", "x" }, result.BlockerIds);
        }

        [Test]
        public void EmptyLaneHasNoWork()
        {
            var result = PressDropOrder.Plan(F.Pallets, Route, new[] { Array.Empty<P>() }).Operation;
            Assert.IsTrue(result.Complete);
            Assert.AreEqual(0, result.Removed.Count);
        }

        [Test]
        public void FitGatesOperationBeforeValidation()
        {
            void Check(F? declared, V expected)
            {
                var result = PressDropOrder.Plan(declared, null, null);
                Assert.AreEqual(expected, result.Fit);
                Assert.IsNull(result.Operation);
            }
            Check(null, V.Unknown);
            Check((F)128, V.Unknown);
            Check(F.None, V.Incompatible);
            Check(F.Refrigeration, V.Incompatible);
        }

        [Test]
        public void RejectsInvalidManifestEvenBeyondBlockage()
        {
            var empty = Array.Empty<P[]>();
            Assert.Throws<ArgumentNullException>(() => PressDropOrder.Plan(F.Pallets, null, empty));
            Assert.Throws<ArgumentNullException>(() => PressDropOrder.Plan(F.Pallets, Route, null));
            Assert.Throws<ArgumentException>(() => PressDropOrder.Plan(F.Pallets, new[] { " " }, empty));
            Assert.Throws<ArgumentException>(() => PressDropOrder.Plan(F.Pallets, new[] { "A", "A" }, empty));
            Assert.Throws<ArgumentException>(() => PressDropOrder.Plan(F.Pallets, Route, new P[][] { null }));
            Assert.Throws<ArgumentException>(() => PressDropOrder.Plan(F.Pallets, Route,
                new[] { new[] { new P(" ", "A") } }));
            Assert.Throws<ArgumentException>(() => PressDropOrder.Plan(F.Pallets, Route,
                new[] { new[] { new P("x", "a") } }));
            Assert.Throws<ArgumentException>(() => PressDropOrder.Plan(F.Pallets, Route,
                new[] { new[] { new P("x", "B"), new P("y", "Z") }, new[] { new P("x", "A") } }));
        }

        [Test]
        public void RepeatableWithoutReorderingInputs()
        {
            var stops = new[] { "Z", "A" };
            var row = new[] { new P("z", "Z"), new P("a", "A") };
            var rows = new[] { row };
            var first = PressDropOrder.Plan(F.Pallets, stops, rows).Operation;
            var second = PressDropOrder.Plan(F.Pallets, stops, rows).Operation;
            CollectionAssert.AreEqual(first.Removed, second.Removed);
            CollectionAssert.AreEqual(new[] { "Z", "A" }, stops);
            CollectionAssert.AreEqual(new[] { new P("z", "Z"), new P("a", "A") }, rows[0]);
        }
    }
}
