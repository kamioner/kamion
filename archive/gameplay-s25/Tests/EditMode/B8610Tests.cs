using System;
using Game.Gameplay;
using NUnit.Framework;
using Feature = Game.Gameplay.CargoFit.Feature;
using Verdict = Game.Gameplay.CargoFit.Verdict;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: fictional branch manifest and scan events.
    public sealed class B8610Tests
    {
        [Test]
        public void FirstScansKeepOrderAndMissingIdsUseOrdinal()
        {
            var expected = new[] { "a", "Z", "B", "A" };
            var scans = new[] { "Y", "B", "X", "A", "B" };
            for (int run = 0; run < 2; run++)
            {
                var response = LibraryRunScan.Compare(expected, scans, Feature.Pallets);
                Assert.That(response.Status, Is.EqualTo(Verdict.Compatible));
                Assert.That(response.Result.Accepted, Is.EqualTo(new[] { "B", "A" }));
                Assert.That(response.Result.Missing, Is.EqualTo(new[] { "Z", "a" }));
                Assert.That(response.Result.Foreign, Is.EqualTo(new[] { "Y", "X" }));
                Assert.That(response.Result.Rescans, Is.EqualTo(1));
            }
            Assert.That(expected, Is.EqualTo(new[] { "a", "Z", "B", "A" }));
            Assert.That(scans, Is.EqualTo(new[] { "Y", "B", "X", "A", "B" }));
        }

        [Test]
        public void ForeignRescansCountEvenAfterAnAcceptedBook()
        {
            var result = LibraryRunScan.Compare(new[] { "A" },
                new[] { "a", "A", "a", "a" }, Feature.Pallets).Result;
            Assert.That(result.Accepted, Is.EqualTo(new[] { "A" }));
            Assert.That(result.Foreign, Is.EqualTo(new[] { "a" }));
            Assert.That(result.Missing, Is.Empty);
            Assert.That(result.Rescans, Is.EqualTo(2));
        }

        [Test]
        public void NoScansLeaveEverythingMissing()
        {
            var result = LibraryRunScan.Compare(new[] { "A" }, Array.Empty<string>(), Feature.Pallets).Result;
            Assert.That(result.Missing, Is.EqualTo(new[] { "A" }));
            Assert.That(result.Accepted, Is.Empty);
            Assert.That(result.Foreign, Is.Empty);
            Assert.That(result.Rescans, Is.Zero);
        }

        [Test]
        public void InvalidInputThrows()
        {
            var empty = Array.Empty<string>();
            Assert.Throws<ArgumentNullException>(() => LibraryRunScan.Compare(null, empty, Feature.Pallets));
            Assert.Throws<ArgumentNullException>(() => LibraryRunScan.Compare(empty, null, Feature.Pallets));
            Assert.Throws<ArgumentException>(() => LibraryRunScan.Compare(new[] { "A", "A" }, empty, Feature.Pallets));
            Assert.Throws<ArgumentException>(() => LibraryRunScan.Compare(new string[] { null }, empty, Feature.Pallets));
            Assert.Throws<ArgumentException>(() => LibraryRunScan.Compare(empty, new[] { "X", " " }, Feature.Pallets));
            Assert.Throws<ArgumentException>(() => LibraryRunScan.Compare(empty, new[] { " X" }, Feature.Pallets));
        }

        [Test]
        public void CargoGatePrecedesInputValidation()
        {
            var unknown = LibraryRunScan.Compare(null, null, null);
            Assert.That(unknown.Status, Is.EqualTo(Verdict.Unknown));
            Assert.That(unknown.Result, Is.Null);
            var blocked = LibraryRunScan.Compare(null, null, Feature.None);
            Assert.That(blocked.Status, Is.EqualTo(Verdict.Incompatible));
            Assert.That(blocked.Result, Is.Null);
        }
    }
}
