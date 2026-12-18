using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.OrchestraKit;

namespace Game.Tests
{
    // WORKING_VALUE: synthetic accessory IDs and scan sequences.
    public sealed class B4503Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        private static Scan Put(string id) => new Scan(id, Operation.Insert);
        private static Scan Take(string id) => new Scan(id, Operation.Remove);

        [Test]
        public void OnlyLastUnbrokenMatchCounts()
        {
            var ids = new[] { "b", "a" };
            var scans = new[] { Put("a"), Put("b"), Take("a"), Put("a"), Put("b"), Take("x") };
            var original = (Scan[])scans.Clone();
            var result = Check(Pallets | CargoFit.Feature.Refrigeration, ids, scans);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Status);
            Assert.AreEqual(3, result.CloseIndex);
            Assert.AreEqual(new[] { "b", "a" }, ids);
            Assert.AreEqual(original, scans);
        }

        [Test]
        public void FinalRemovalLeavesNoPlan()
        {
            var result = Check(Pallets, new[] { "a" }, new[] { Put("a"), Take("a") });
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Status);
            Assert.IsNull(result.CloseIndex);
        }

        [Test]
        public void ExactOrdinalSetExcludesExtras()
        {
            var ids = new[] { "A" };
            Assert.IsNull(Check(Pallets, ids, new[] { Put("a") }).CloseIndex);
            Assert.IsNull(Check(Pallets, ids, new[] { Put("A"), Put("a") }).CloseIndex);
            Assert.AreEqual(2, Check(Pallets, ids, new[] { Put("A"), Put("a"), Take("a") }).CloseIndex);
        }

        [Test]
        public void FirstScanAndEmptyInputs()
        {
            var empty = Array.Empty<string>();
            Assert.IsNull(Check(Pallets, empty, Array.Empty<Scan>()).CloseIndex);
            Assert.AreEqual(0, Check(Pallets, new[] { "a" }, new[] { Put("a"), Put("a") }).CloseIndex);
            Assert.AreEqual(1, Check(Pallets, empty, new[] { Put("a"), Take("a") }).CloseIndex);
        }

        [Test]
        public void CargoGatePrecedesInputAccess()
        {
            var unknown = Check(null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Status);
            Assert.IsNull(unknown.CloseIndex);
            var rejected = Check(CargoFit.Feature.None, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, rejected.Status);
            Assert.IsNull(rejected.CloseIndex);
            Assert.AreEqual(CargoFit.Verdict.Unknown, Check((CargoFit.Feature)int.MaxValue, null, null).Status);
        }

        [Test]
        public void InvalidDefinitionsThrow()
        {
            var scans = Array.Empty<Scan>();
            Assert.Throws<ArgumentNullException>(() => Check(Pallets, null, scans));
            Assert.Throws<ArgumentNullException>(() => Check(Pallets, Array.Empty<string>(), null));
            Assert.Throws<ArgumentException>(() => Check(Pallets, new[] { "" }, scans));
            Assert.Throws<ArgumentException>(() => Check(Pallets, new[] { "a", "a" }, scans));
        }

        [Test]
        public void ValidateEvenAfterMatch()
        {
            var ids = new[] { "a" };
            Assert.Throws<ArgumentException>(() => Check(Pallets, ids, new[] { Put("a"), default(Scan) }));
            Assert.Throws<ArgumentException>(() => Check(Pallets, ids, new[] { Take(" ") }));
            Assert.Throws<ArgumentOutOfRangeException>(() => Check(Pallets, ids, new[] { new Scan("a", (Operation)int.MinValue) }));
        }
    }
}
