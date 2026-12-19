using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.KilnTileDeposit;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: sample IDs and deposits in grosze.
    public class B7114Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void PartialReturnPreservesOrderAndInputs()
        {
            var issued = new[] { new Crate("A", 1250), new Crate("B", 3400), new Crate("C", 1250) };
            var scans = new[] { "B", "a", "B", "A" };
            var first = Calculate(Pallets | CargoFit.Feature.LooseBulk, issued, scans);
            Assert.That(first.Verdict, Is.EqualTo(CargoFit.Verdict.Compatible));
            Assert.That(first.Settlement.RefundGrosze, Is.EqualTo(4650L));
            Assert.That(first.Settlement.LockedGrosze, Is.EqualTo(1250L));
            Assert.That(first.Settlement.Scans, Is.EqualTo(new[] {
                ScanStatus.Accepted, ScanStatus.Foreign, ScanStatus.Duplicate, ScanStatus.Accepted }));
            Assert.That(scans, Is.EqualTo(new[] { "B", "a", "B", "A" }));
            Assert.That(issued, Is.EqualTo(new[] { new Crate("A", 1250), new Crate("B", 3400), new Crate("C", 1250) }));
            var again = Calculate(Pallets | CargoFit.Feature.LooseBulk, issued, scans).Settlement;
            Assert.That(again.RefundGrosze, Is.EqualTo(first.Settlement.RefundGrosze));
            Assert.That(again.LockedGrosze, Is.EqualTo(first.Settlement.LockedGrosze));
            Assert.That(again.Scans, Is.EqualTo(first.Settlement.Scans));
        }

        [Test]
        public void BeforeAndAfterFullReturn()
        {
            var issued = new[] { new Crate("A", long.MaxValue - 1), new Crate("a", 1) };
            var before = Calculate(Pallets, issued, Array.Empty<string>()).Settlement;
            Assert.That(before.RefundGrosze, Is.Zero);
            Assert.That(before.LockedGrosze, Is.EqualTo(long.MaxValue));
            var after = Calculate(Pallets, issued, new[] { "a", "A", "A" }).Settlement;
            Assert.That(after.RefundGrosze, Is.EqualTo(long.MaxValue));
            Assert.That(after.LockedGrosze, Is.Zero);
            Assert.That(after.Scans[2], Is.EqualTo(ScanStatus.Duplicate));
        }

        [Test]
        public void ForeignNumberWithoutIssues()
        {
            var result = Calculate(Pallets, Array.Empty<Crate>(), new[] { "X" }).Settlement;
            Assert.That(result.Scans[0], Is.EqualTo(ScanStatus.Foreign));
            Assert.That(result.RefundGrosze, Is.Zero);
            Assert.That(result.LockedGrosze, Is.Zero);
        }

        [TestCase(-1, CargoFit.Verdict.Unknown)]
        [TestCase(8, CargoFit.Verdict.Unknown)]
        [TestCase(0, CargoFit.Verdict.Incompatible)]
        [TestCase(2, CargoFit.Verdict.Incompatible)]
        public void FitCheckedFirst(int flags, CargoFit.Verdict expected)
        {
            CargoFit.Feature? declared = flags == -1 ? (CargoFit.Feature?)null : (CargoFit.Feature)flags;
            var result = Calculate(declared, null, null);
            Assert.That(result.Verdict, Is.EqualTo(expected));
            Assert.That(result.Settlement, Is.Null);
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase(" ")]
        [TestCase(" A")]
        [TestCase("A ")]
        public void InvalidId(string id)
        {
            Assert.Throws<ArgumentException>(() => Calculate(Pallets, new[] { new Crate(id, 1) }, Array.Empty<string>()));
            Assert.Throws<ArgumentException>(() => Calculate(Pallets, Array.Empty<Crate>(), new[] { id }));
        }

        [TestCase(0)]
        [TestCase(-1)]
        public void NonPositiveRate(int rate)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                Calculate(Pallets, new[] { new Crate("A", rate) }, Array.Empty<string>()));
        }

        [Test]
        public void InvalidManifest()
        {
            Assert.Throws<ArgumentNullException>(() => Calculate(Pallets, null, Array.Empty<string>()));
            Assert.Throws<ArgumentNullException>(() => Calculate(Pallets, Array.Empty<Crate>(), null));
            Assert.Throws<ArgumentException>(() => Calculate(Pallets,
                new[] { new Crate("A", 1), new Crate("A", 2) }, Array.Empty<string>()));
            Assert.Throws<OverflowException>(() => Calculate(Pallets,
                new[] { new Crate("A", long.MaxValue), new Crate("B", 1) }, new[] { "B" }));
        }
    }
}
