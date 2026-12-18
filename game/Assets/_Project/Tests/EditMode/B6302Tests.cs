using System;
using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.FoldCrateHinges;
using F = Game.Gameplay.CargoFit.Feature;
using V = Game.Gameplay.CargoFit.Verdict;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic IDs and simulation minutes.
    public class B6302Tests
    {
        private static readonly string[] One = { "L" };

        [Test]
        public void LatestPerHingeIncludesPickup()
        {
            var result = Check(F.Pallets | F.Refrigeration, 10, new[] { "R", "L" }, new[]
            {
                new Reading("b", "L", 10, true),
                new Reading("c", "R", 0, true),
                new Reading("a", "L", 9, false),
                new Reading("d", "R", 11, false)
            });
            Assert.AreEqual(V.Compatible, result.Status);
            Assert.AreEqual(Decision.Foldable, result.Result.Outcome);
            Assert.AreEqual("b", result.Result.Latest["L"].Value.Id);
            Assert.AreEqual("c", result.Result.Latest["R"].Value.Id);
        }

        [Test]
        public void RepairOnlyCountsWhenReached()
        {
            var history = new[] { new Reading("fix", "L", 11, true), new Reading("x", "L", 10, false) };
            Assert.AreEqual(Decision.Blocked, Check(F.Pallets, 10, One, history).Result.Outcome);
            Assert.AreEqual(Decision.Foldable, Check(F.Pallets, 11, One, history).Result.Outcome);
        }

        [Test]
        public void FailureOverridesMissingInEitherOrder()
        {
            var both = new[] { "L", "R" };
            foreach (var id in both)
            {
                var history = new[] { new Reading("x", id, 1, false) };
                var early = Check(F.Pallets, 0, both, history).Result;
                Assert.AreEqual(Decision.InspectionRequired, early.Outcome);
                Assert.IsNull(early.Latest[id]);
                Assert.AreEqual(Decision.Blocked, Check(F.Pallets, 1, both, history).Result.Outcome);
            }
            Assert.AreEqual(Decision.InspectionRequired, Check(F.Pallets, 0, One, Array.Empty<Reading>()).Result.Outcome);
        }

        [Test]
        public void ConflictUsesOrdinalIdWithoutMutatingInput()
        {
            var first = new Reading("Z", "L", long.MaxValue, false);
            var second = new Reading("a", "L", long.MaxValue, true);
            var history = new[] { second, first };
            foreach (var rows in new[] { history, new[] { first, second }, history })
            {
                var result = Check(F.Pallets, long.MaxValue, One, rows).Result;
                Assert.AreEqual("Z", result.Latest["L"].Value.Id);
                Assert.AreEqual(Decision.Blocked, result.Outcome);
            }
            Assert.AreEqual(second, history[0]);
            Assert.AreEqual(first, history[1]);
        }

        [Test]
        public void GateSkipsOperation()
        {
            foreach (var feature in new F?[] { null, (F)8, F.None, F.LooseBulk })
            {
                var gate = Check(feature, -1, null, null);
                Assert.AreEqual(feature == F.None || feature == F.LooseBulk ? V.Incompatible : V.Unknown, gate.Status);
                Assert.IsNull(gate.Result);
            }
        }

        [Test]
        public void InvalidDefinitions()
        {
            var empty = Array.Empty<Reading>();
            Assert.Throws<ArgumentNullException>(() => Check(F.Pallets, 0, null, empty));
            Assert.Throws<ArgumentNullException>(() => Check(F.Pallets, 0, One, null));
            Assert.Throws<ArgumentOutOfRangeException>(() => Check(F.Pallets, -1, One, empty));
            foreach (var ids in new[] { Array.Empty<string>(), new[] { " " }, new[] { "L", "L" }, new[] { " L" } })
                Assert.Throws<ArgumentException>(() => Check(F.Pallets, 0, ids, empty));
        }

        [Test]
        public void InvalidHistory()
        {
            var bad = new Reading("x", "L", -1, false);
            Assert.Throws<ArgumentOutOfRangeException>(() => Check(F.Pallets, 0, One, new[] { bad }));
            var ok = new Reading("x", "L", 0, true);
            foreach (var row in new[] { default(Reading), new Reading(" ", "L", 0, false),
                new Reading("y", "l", 0, true), new Reading("x", "L", 1, false) })
                Assert.Throws<ArgumentException>(() => Check(F.Pallets, 0, One, new[] { ok, row }));
        }
    }
}
