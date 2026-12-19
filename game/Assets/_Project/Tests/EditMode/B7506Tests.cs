using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.ClockDialCases;
using F = Game.Gameplay.CargoFit.Feature;
using V = Game.Gameplay.CargoFit.Verdict;

namespace Game.Tests
{
    public sealed class B7506Tests
    {
        // WORKING_VALUE, grams
        private static readonly (string, long, long)[] Pallets = { ("a", 5, 25), ("Z", 10, 60) };
        private static readonly (string, long, string)[] Boxes =
            { ("b", 3, "Z"), ("c", 7, "Z"), ("d", 5, "a") };
        private static readonly (string, long, string)[] Items =
            { ("x", 10, "b"), ("y", 20, "c"), ("z", 10, "b"), ("w", 15, "d") };

        [Test]
        public void ExactLimitsAndRepeatability()
        {
            var pallets = ((string, long, long)[])Pallets.Clone();
            var boxes = ((string, long, string)[])Boxes.Clone();
            var items = ((string, long, string)[])Items.Clone();
            for (int i = 0; i < 2; i++)
            {
                var response = Check(F.Pallets | F.LooseBulk, 85, pallets, boxes, items);
                Assert.AreEqual(V.Compatible, response.Status);
                var r = response.Result;
                Assert.IsTrue(r.Feasible);
                Assert.AreEqual(85L, r.GrossG);
                Assert.AreEqual(0L, r.ExcessG);
                Assert.AreEqual(2, r.Pallets.Count);
                Assert.AreEqual("Z", r.Pallets[0].PalletId);
                Assert.AreEqual(60L, r.Pallets[0].GrossG);
                Assert.AreEqual("a", r.Pallets[1].PalletId);
                Assert.AreEqual(25L, r.Pallets[1].GrossG);
                CollectionAssert.AreEqual(Pallets, pallets);
                CollectionAssert.AreEqual(Boxes, boxes);
                CollectionAssert.AreEqual(Items, items);
            }
        }

        [Test]
        public void OnlyTripOverloaded()
        {
            var r = Check(F.Pallets, 84, Pallets, Boxes, Items).Result;
            Assert.IsFalse(r.Feasible);
            Assert.AreEqual(1L, r.ExcessG);
            Assert.AreEqual(0L, r.Pallets[0].ExcessG);
            Assert.AreEqual(0L, r.Pallets[1].ExcessG);
        }

        [Test]
        public void IndependentPalletLimits()
        {
            var p = new[] { ("Z", 10L, 59L), ("a", 5L, 50L) };
            var r = Check(F.Pallets, 90, p, Boxes, Items).Result;
            Assert.IsFalse(r.Feasible);
            Assert.AreEqual(0L, r.ExcessG);
            Assert.AreEqual(1L, r.Pallets[0].ExcessG);
            Assert.AreEqual(0L, r.Pallets[1].ExcessG);
            p[1] = ("a", 5, 20);
            r = Check(F.Pallets, 82, p, Boxes, Items).Result;
            Assert.AreEqual(3L, r.ExcessG);
            Assert.AreEqual(1L, r.Pallets[0].ExcessG);
            Assert.AreEqual(5L, r.Pallets[1].ExcessG);
        }

        [Test]
        public void GatePrecedesValidation()
        {
            foreach (F? f in new F?[] { null, (F)9, F.None, F.Refrigeration })
            {
                var response = Check(f, -1, null, null, null);
                Assert.AreEqual(f == null || f == (F)9 ? V.Unknown : V.Incompatible, response.Status);
                Assert.IsNull(response.Result);
            }
        }

        [Test]
        public void DuplicateAssignments()
        {
            Assert.Throws<ArgumentException>(() => Check(F.Pallets, 85, Pallets,
                new[] { ("b", 3L, "Z"), ("b", 3L, "a") }, new[] { ("x", 1L, "b") }));
            Assert.Throws<ArgumentException>(() => Check(F.Pallets, 85, Pallets, Boxes,
                new[] { ("x", 1L, "b"), ("x", 1L, "d") }));
            Assert.Throws<ArgumentException>(() => Check(F.Pallets, 85,
                new[] { ("Z", 1L, 2L), ("a", 1L, 2L), ("Z", 1L, 2L) }, Boxes, Items));
        }

        [Test]
        public void InvalidManifest()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => Check(F.Pallets, 0, Pallets, Boxes, Items));
            Assert.Throws<ArgumentException>(() => Check(F.Pallets, 85, null, Boxes, Items));
            Assert.Throws<ArgumentException>(() => Check(F.Pallets, 85, Pallets, Boxes, Array.Empty<(string,long,string)>()));
            Assert.Throws<ArgumentException>(() => Check(F.Pallets, 85, new[] { ("Z", -1L, 2L) }, Boxes, Items));
            Assert.Throws<ArgumentException>(() => Check(F.Pallets, 85, Pallets, new[] { ("b", 1L, "z") }, Items));
            foreach (var bad in new[] { (" ", 1L, "b"), ("x", 0L, "b"), ("x", 1L, "B") })
                Assert.Throws<ArgumentException>(() => Check(F.Pallets, 85, Pallets, Boxes, new[] { bad }));
        }

        [Test]
        public void CheckedPalletAndTripSums()
        {
            var p = new[] { ("Z", long.MaxValue - 50, long.MaxValue), ("a", 0L, 25L) };
            Assert.Throws<OverflowException>(() => Check(F.Pallets, long.MaxValue, p, Boxes, Items));
            p[0] = ("Z", long.MaxValue - 49, long.MaxValue);
            Assert.Throws<OverflowException>(() => Check(F.Pallets, long.MaxValue, p, Boxes, Items));
            p[0] = ("Z", long.MaxValue - 70, long.MaxValue);
            Assert.AreEqual(long.MaxValue, Check(F.Pallets, long.MaxValue, p, Boxes, Items).Result.GrossG);
        }
    }
}
