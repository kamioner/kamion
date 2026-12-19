using System;
using System.Linq;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.ClockDialSectors;

namespace Game.Tests
{
    // WORKING_VALUE: synthetic manifests.
    public sealed class B7501Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void ChecksEachDialInOrderWithoutChangingInput()
        {
            var parts = new[] { new Sector(2, 3), new Sector(1, 3) };
            var batch = new[] { new Dial("z", 2, 3, parts), new Dial("Z", 2, 3, Array.Empty<Sector>()) };
            var result = Check(Pallets | CargoFit.Feature.Refrigeration, batch);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Verdict);
            Assert.AreEqual("z", result.Reports[0].Id);
            Assert.AreEqual(Status.Ready, result.Reports[0].State);
            Assert.AreEqual(Status.Blocked, result.Reports[1].State);
            CollectionAssert.AreEqual(new[] { 1, 2 }, result.Reports[1].Missing());
            Assert.AreEqual(2, parts[0].Number);
        }

        [Test]
        public void OlderReplacementLeavesGapOnEveryRun()
        {
            var parts = new[] { new Sector(1, 2), new Sector(2, 1), new Sector(3, 2) };
            var batch = new[] { new Dial("A", 3, 2, parts) };
            for (int i = 0; i < 2; i++)
            {
                var report = Check(Pallets, batch).Reports.Single();
                Assert.AreEqual(Status.Blocked, report.State);
                CollectionAssert.AreEqual(new[] { 2 }, report.Missing());
                CollectionAssert.AreEqual(new[] { parts[1] }, report.Foreign);
                Assert.IsEmpty(report.Duplicates);
            }
        }

        [Test]
        public void ExtraCopiesBlockEvenWhenComplete()
        {
            var parts = new[] { new Sector(1, 1), new Sector(1, 2), new Sector(1, 3), new Sector(1, 2) };
            var report = Check(Pallets, new[] { new Dial("A", 1, 2, parts) }).Reports.Single();
            Assert.AreEqual(Status.Blocked, report.State);
            Assert.AreEqual(0, report.MissingCount);
            CollectionAssert.AreEqual(parts.Skip(1), report.Duplicates);
            CollectionAssert.AreEqual(new[] { parts[0], parts[2] }, report.Foreign);
        }

        [Test]
        public void InvalidNumbersAreReportedInOrder()
        {
            var parts = new[] { new Sector(3, 1), new Sector(0, 1), new Sector(int.MinValue, 1) };
            var report = Check(Pallets, new[] { new Dial("A", 2, 1, parts) }).Reports.Single();
            Assert.AreEqual(Status.InvalidData, report.State);
            CollectionAssert.AreEqual(parts, report.OutOfRange);
            Assert.AreEqual(2, report.MissingCount);
        }

        [Test]
        public void SparseMaximumDoesNotAllocateByCount()
        {
            var dial = new Dial("A", int.MaxValue, 1, new[] { new Sector(int.MaxValue, 1) });
            var report = Check(Pallets, new[] { dial }).Reports.Single();
            Assert.AreEqual(int.MaxValue - 1, report.MissingCount);
            Assert.AreEqual(1, report.Missing().First());
        }

        [Test]
        public void GatePrecedesValidation()
        {
            foreach (var feature in new CargoFit.Feature?[] { null, (CargoFit.Feature)8, CargoFit.Feature.None })
            {
                var result = Check(feature, null);
                Assert.AreEqual(feature == CargoFit.Feature.None ? CargoFit.Verdict.Incompatible :
                    CargoFit.Verdict.Unknown, result.Verdict);
                Assert.IsNull(result.Reports);
            }
        }

        [Test]
        public void RejectsMalformedDeclarations()
        {
            var empty = Array.Empty<Sector>();
            var dial = new Dial("A", 1, 1, empty);
            Assert.Throws<ArgumentNullException>(() => Check(Pallets, null));
            Assert.Throws<ArgumentException>(() => Check(Pallets, new[] { dial, dial }));
            foreach (var bad in new[]
            {
                new Dial(" ", 1, 1, empty), new Dial(" A", 1, 1, empty),
                new Dial("A", 0, 1, empty), new Dial("A", 1, -1, empty),
                new Dial("A", 1, 1, null), new Dial("A", 1, 1, new[] { new Sector(1, 0) })
            })
                Assert.Throws<ArgumentException>(() => Check(Pallets, new[] { bad }));
        }
    }
}
