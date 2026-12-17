using System;
using Game.Gameplay;
using NUnit.Framework;
using F = Game.Gameplay.CargoFit.Feature;
using V = Game.Gameplay.CargoFit.Verdict;
using static Game.Gameplay.PalletScanReconcile;

namespace Game.Tests.EditMode
{
    public class B1613Tests
    {
        [Test]
        public void GatePrecedesInputValidation()
        {
            Assert.AreEqual(V.Unknown, Check(null, null, null).Status);
            Assert.AreEqual(V.Unknown, Check((F)8, null, null).Status);
            var blocked = Check(F.None, null, null);
            Assert.AreEqual(V.Incompatible, blocked.Status);
            Assert.IsEmpty(blocked.Missing);
            Assert.IsEmpty(blocked.Foreign);
            Assert.IsEmpty(blocked.Repeats);
        }

        [Test]
        public void EqualTotalsCanHideMissingIdsAndForeignRepeats()
        {
            var plan = new[] { "B", "A", "a", "C", "D" };
            var scans = new[] { "A", "X", "X", "A", "X" };
            var result = Check(F.Pallets, plan, scans);
            Assert.AreEqual(V.Compatible, result.Status);
            CollectionAssert.AreEqual(new[] { "B", "a", "C", "D" }, result.Missing);
            CollectionAssert.AreEqual(new[] { "X" }, result.Foreign);
            Assert.AreEqual(2, result.Repeats.Count);
            Assert.AreEqual(2, result.Repeats["X"]);
            Assert.AreEqual(1, result.Repeats["A"]);
            CollectionAssert.AreEqual(new[] { "B", "A", "a", "C", "D" }, plan);
            CollectionAssert.AreEqual(new[] { "A", "X", "X", "A", "X" }, scans);
        }

        [Test]
        public void EmptyAndCompleteSequences()
        {
            var empty = Array.Empty<string>();
            var ids = new[] { "Z", "z" };
            CollectionAssert.AreEqual(ids, Check(F.Pallets, ids, empty).Missing);
            CollectionAssert.AreEqual(ids, Check(F.Pallets, empty, ids).Foreign);
            var result = Check(F.Pallets | F.Refrigeration, ids, new[] { "z", "Z" });
            Assert.AreEqual(V.Compatible, result.Status);
            Assert.IsEmpty(result.Missing);
            Assert.IsEmpty(result.Foreign);
            Assert.IsEmpty(result.Repeats);
        }

        [Test]
        public void RejectsInvalidInputs()
        {
            var empty = Array.Empty<string>();
            Assert.Throws<ArgumentNullException>(() => Check(F.Pallets, null, empty));
            Assert.Throws<ArgumentNullException>(() => Check(F.Pallets, empty, null));
            Assert.Throws<ArgumentException>(() => Check(F.Pallets, new[] { "A", "A" }, empty));
            foreach (string id in new[] { null, "", " " })
            {
                Assert.Throws<ArgumentException>(() => Check(F.Pallets, new[] { id }, empty));
                Assert.Throws<ArgumentException>(() => Check(F.Pallets, empty, new[] { id }));
            }
        }
    }
}
