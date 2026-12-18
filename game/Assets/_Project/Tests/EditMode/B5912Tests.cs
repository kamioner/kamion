using System;
using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.GlazeProofScan;

namespace Game.Tests.EditMode
{
    public sealed class B5912Tests
    {
        // WORKING_VALUE: sample pallet and site IDs.
        private const CargoFit.Feature Load = CargoFit.Feature.Pallets;
        private static Pallet[] Manifest() => new[]
        {
            new Pallet("z", "A"), new Pallet("P", "A"), new Pallet("B", "A"),
            new Pallet("Q", "a"), new Pallet("p", "A")
        };

        [Test]
        public void MixedScansKeepOrderAndRepeatEveryIdAfterFirstSight()
        {
            var manifest = Manifest();
            var scans = new[] { "X", "Q", "p", "X", "P", "Q", "X", "p" };
            var original = (string[])scans.Clone();
            var result = Check(Load | CargoFit.Feature.Refrigeration, "A", manifest, scans);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Status);
            Assert.AreEqual(new[]
            {
                ("X", Kind.Foreign), ("Q", Kind.OtherSite), ("p", Kind.Accepted),
                ("X", Kind.Duplicate), ("P", Kind.Accepted), ("Q", Kind.Duplicate),
                ("X", Kind.Duplicate), ("p", Kind.Duplicate)
            }, result.Result.Events);
            Assert.AreEqual(new[] { "B", "z" }, result.Result.Missing);
            var again = Check(Load, "A", manifest, scans).Result;
            Assert.AreEqual(result.Result.Events, again.Events);
            Assert.AreEqual(result.Result.Missing, again.Missing);
            Assert.AreEqual(original, scans);
            Assert.AreEqual(Manifest(), manifest);
        }

        [Test]
        public void EmptyStreamMissesOnlyThisSiteInOrdinalOrder()
        {
            var report = Check(Load, "A", Manifest(), Array.Empty<string>()).Result;
            Assert.IsEmpty(report.Events);
            Assert.AreEqual(new[] { "B", "P", "p", "z" }, report.Missing);
        }

        [Test]
        public void CompleteDelivery()
        {
            var report = Check(Load, "a", Manifest(), new[] { "Q" }).Result;
            Assert.AreEqual(new[] { ("Q", Kind.Accepted) }, report.Events);
            Assert.IsEmpty(report.Missing);
        }

        [Test]
        public void EmptyManifestStillDetectsForeignRepeat()
        {
            var report = Check(Load, "A", Array.Empty<Pallet>(), new[] { "X", "X" }).Result;
            Assert.AreEqual(new[] { ("X", Kind.Foreign), ("X", Kind.Duplicate) }, report.Events);
            Assert.IsEmpty(report.Missing);
        }

        [Test]
        public void FitPrecedesValidation()
        {
            var unknown = Check(null, null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Status);
            Assert.IsNull(unknown.Result);
            var invalid = Check((CargoFit.Feature)(-1), null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, invalid.Status);
            Assert.IsNull(invalid.Result);
            var blocked = Check(CargoFit.Feature.None, null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, blocked.Status);
            Assert.IsNull(blocked.Result);
        }

        [Test]
        public void RejectsInvalidData()
        {
            var empty = Array.Empty<string>();
            Assert.Throws<ArgumentNullException>(() => Check(Load, "A", null, empty));
            Assert.Throws<ArgumentNullException>(() => Check(Load, "A", Manifest(), null));
            Assert.Throws<ArgumentException>(() => Check(Load, " ", Manifest(), empty));
            Assert.Throws<ArgumentException>(() => Check(Load, "A", new[] { default(Pallet) }, empty));
            Assert.Throws<ArgumentException>(() => Check(Load, "A", new[] { new Pallet("P", "") }, empty));
            Assert.Throws<ArgumentException>(() => Check(Load, "A", Manifest(), new[] { "P", null }));
            Assert.Throws<ArgumentException>(() => Check(Load, "A", Manifest(), new[] { " " }));
            Assert.Throws<ArgumentException>(() => Check(Load, "A",
                new[] { new Pallet("P", "A"), new Pallet("P", "B") }, empty));
        }
    }
}
