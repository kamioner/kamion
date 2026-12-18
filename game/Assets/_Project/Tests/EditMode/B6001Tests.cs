using System;
using System.Linq;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.BilliardSlateRun;
using F = Game.Gameplay.CargoFit.Feature;
using V = Game.Gameplay.CargoFit.Verdict;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: all sample manifests.
    public class B6001Tests
    {
        private static Order[] Orders() => new[] { new Order("A", 3) };

        [Test]
        public void InterleavedSetsUseOrdinalIds()
        {
            var result = Check(F.Pallets | F.Refrigeration,
                new[] { new Order("a", 1), new Order("A", 2) },
                new[] { new Slate("x", "A", 2), new Slate("X", "a", 1), new Slate("y", "A", 1) });
            Assert.AreEqual(V.Compatible, result.Fit);
            Assert.IsTrue(result.CanRelease);
            Assert.AreEqual("a,A", string.Join(",", result.Sets.Select(s => s.SetId)));
        }

        [Test]
        public void CorrectCountWithDuplicateBlocksReleaseUntilCorrected()
        {
            var load = new[] { new Slate("x", "A", 1), new Slate("y", "A", 2), new Slate("z", "A", 2) };
            var before = Check(F.Pallets, Orders(), load);
            Assert.IsFalse(before.CanRelease);
            Assert.AreEqual(3, before.Sets.Single().Missing.Single());
            Assert.AreEqual("z", before.Sets.Single().Duplicates.Single().Id);
            load[2] = new Slate("z", "A", 3);
            Assert.IsTrue(Check(F.Pallets, Orders(), load).CanRelease);
            Assert.AreEqual(2, before.Sets.Single().Duplicates.Single().Index);
        }

        [Test]
        public void ForeignIndicesAndUnorderedSetsStaySeparate()
        {
            var result = Check(F.Pallets, Orders(), new[] {
                new Slate("x", "B", 1), new Slate("y", "A", 0), new Slate("z", "A", 4) });
            Assert.IsFalse(result.CanRelease);
            Assert.AreEqual("1,2,3", string.Join(",", result.Sets[0].Missing));
            Assert.AreEqual("0,4", string.Join(",", result.Sets[0].Foreign.Select(s => s.Index)));
            Assert.AreEqual("x", result.Sets[1].Foreign.Single().Id);
        }

        [Test]
        public void MaximumOrderWithNoSlates()
        {
            var set = Check(F.Pallets, new[] { new Order("A", int.MaxValue) }, Array.Empty<Slate>()).Sets.Single();
            Assert.AreEqual(int.MaxValue, set.MissingCount);
            Assert.AreEqual(1, set.Missing.First());
            Assert.IsFalse(set.CanRelease);
        }

        [Test]
        public void RepeatPreservesInputAndDuplicateOrder()
        {
            var load = new[] { new Slate("b", "A", 2), new Slate("z", "A", 2), new Slate("a", "A", 2) };
            for (int i = 0; i < 2; i++)
            {
                var set = Check(F.Pallets, Orders(), load).Sets.Single();
                Assert.AreEqual("z,a", string.Join(",", set.Duplicates.Select(s => s.Id)));
                Assert.AreEqual("1,3", string.Join(",", set.Missing));
                Assert.AreEqual("b,z,a", string.Join(",", load.Select(s => s.Id)));
            }
        }

        [Test]
        public void InvalidManifestThrows()
        {
            var empty = Array.Empty<Slate>();
            Assert.Throws<ArgumentNullException>(() => Check(F.Pallets, null, empty));
            Assert.Throws<ArgumentNullException>(() => Check(F.Pallets, Orders(), null));
            Assert.Throws<ArgumentException>(() => Check(F.Pallets, Array.Empty<Order>(), empty));
            Assert.Throws<ArgumentOutOfRangeException>(() => Check(F.Pallets, new[] { new Order("A", 0) }, empty));
            Assert.Throws<ArgumentException>(() => Check(F.Pallets, new[] { new Order(" ", 1) }, empty));
            Assert.Throws<ArgumentException>(() => Check(F.Pallets, new[] { new Order("A", 1), new Order("A", 2) }, empty));
            Assert.Throws<ArgumentException>(() => Check(F.Pallets, Orders(), new[] { new Slate("", "A", 1) }));
            Assert.Throws<ArgumentException>(() => Check(F.Pallets, Orders(), new[] { new Slate("x", null, 1) }));
            Assert.Throws<ArgumentException>(() => Check(F.Pallets, Orders(),
                new[] { new Slate("x", "A", 1), new Slate("x", "B", 2) }));
        }

        [Test]
        public void CargoGateSkipsManifest()
        {
            foreach (F? declared in new F?[] { null, (F)128, F.None, F.LooseBulk })
            {
                var result = Check(declared, null, null);
                Assert.AreEqual(declared == null || declared == (F)128 ? V.Unknown : V.Incompatible, result.Fit);
                Assert.IsFalse(result.CanRelease);
                Assert.AreEqual(0, result.Sets.Count);
            }
        }
    }
}
