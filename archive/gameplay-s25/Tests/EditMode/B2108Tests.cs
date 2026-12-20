using NUnit.Framework;
using Game.Gameplay;
using Feature = Game.Gameplay.CargoFit.Feature;
using static Game.Gameplay.DockTransferHandover;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: all sample IDs and simulation minutes.
    public class B2108Tests
    {
        [Test]
        public void Chain()
        {
            var result = DockTransferHandover.Check(Feature.Pallets, "A",
                new[] { new Transfer("A", "B", 1), new Transfer("B", "C", 2) });
            Assert.AreEqual(Status.Complete, result.State);
            Assert.AreEqual("C", result.LastConfirmed);
            Assert.AreEqual(null, result.FirstBreakIndex);
        }

        [Test]
        public void ForeignSender()
        {
            var result = DockTransferHandover.Check(Feature.Pallets, "A",
                new[] { new Transfer("A", "B", 1), new Transfer("X", "C", 2), new Transfer("B", "D", 3) });
            Assert.AreEqual(Status.Broken, result.State);
            Assert.AreEqual("B", result.LastConfirmed);
            Assert.AreEqual(1, result.FirstBreakIndex);
        }

        [Test]
        public void TimeRegression()
        {
            var result = DockTransferHandover.Check(Feature.Pallets, "A",
                new[] { new Transfer("A", "B", 2), new Transfer("B", "C", 1) });
            Assert.AreEqual(Status.Broken, result.State);
            Assert.AreEqual("B", result.LastConfirmed);
            Assert.AreEqual(1, result.FirstBreakIndex);
        }

        [Test]
        public void Empty()
        {
            var result = DockTransferHandover.Check(Feature.Pallets, "A",
                new Transfer[0]);
            Assert.AreEqual(Status.Complete, result.State);
            Assert.AreEqual("A", result.LastConfirmed);
            Assert.AreEqual(null, result.FirstBreakIndex);
        }

        [Test]
        public void MissingDeclaration()
        {
            var result = DockTransferHandover.Check(null, "A",
                null);
            Assert.AreEqual(Status.Unknown, result.State);
            Assert.AreEqual(null, result.LastConfirmed);
            Assert.AreEqual(null, result.FirstBreakIndex);
        }

        [Test]
        public void NoFeatures()
        {
            var result = DockTransferHandover.Check(Feature.None, "A",
                null);
            Assert.AreEqual(Status.Incompatible, result.State);
            Assert.AreEqual(null, result.LastConfirmed);
            Assert.AreEqual(null, result.FirstBreakIndex);
        }

        [Test]
        public void Ordinal()
        {
            var result = DockTransferHandover.Check(Feature.Pallets, "A",
                new[] { new Transfer("a", "B", 1) });
            Assert.AreEqual(Status.Broken, result.State);
            Assert.AreEqual("A", result.LastConfirmed);
            Assert.AreEqual(0, result.FirstBreakIndex);
        }

        [Test]
        public void SameMinute()
        {
            var result = DockTransferHandover.Check(Feature.Pallets, "A",
                new[] { new Transfer("A", "B", 0), new Transfer("B", "A", 0) });
            Assert.AreEqual(Status.Complete, result.State);
            Assert.AreEqual("A", result.LastConfirmed);
            Assert.AreEqual(null, result.FirstBreakIndex);
        }

        [Test]
        public void Negative()
        {
            var result = DockTransferHandover.Check(Feature.Pallets, "A",
                new[] { new Transfer("A", "B", -1) });
            Assert.AreEqual(Status.Broken, result.State);
            Assert.AreEqual("A", result.LastConfirmed);
            Assert.AreEqual(0, result.FirstBreakIndex);
        }

        [Test]
        public void Maximum()
        {
            var result = DockTransferHandover.Check(Feature.Pallets, "A",
                new[] { new Transfer("A", "B", long.MaxValue), new Transfer("B", "C", long.MaxValue) });
            Assert.AreEqual(Status.Complete, result.State);
            Assert.AreEqual("C", result.LastConfirmed);
            Assert.AreEqual(null, result.FirstBreakIndex);
        }

        [Test]
        public void Self()
        {
            var result = DockTransferHandover.Check(Feature.Pallets, "A",
                new[] { new Transfer("A", "A", 1) });
            Assert.AreEqual(Status.Broken, result.State);
            Assert.AreEqual("A", result.LastConfirmed);
            Assert.AreEqual(0, result.FirstBreakIndex);
        }

        [Test]
        public void Blank()
        {
            var result = DockTransferHandover.Check(Feature.Pallets, "A",
                new[] { new Transfer("A", " ", 1) });
            Assert.AreEqual(Status.Broken, result.State);
            Assert.AreEqual("A", result.LastConfirmed);
            Assert.AreEqual(0, result.FirstBreakIndex);
        }

        [Test]
        public void MissingEvents()
        {
            var result = DockTransferHandover.Check(Feature.Pallets, "A",
                null);
            Assert.AreEqual(Status.InvalidInput, result.State);
            Assert.AreEqual(null, result.LastConfirmed);
            Assert.AreEqual(null, result.FirstBreakIndex);
        }

        [Test]
        public void MissingCustodian()
        {
            var result = DockTransferHandover.Check(Feature.Pallets, null,
                new[] { new Transfer("A", "B", 1) });
            Assert.AreEqual(Status.InvalidInput, result.State);
            Assert.AreEqual(null, result.LastConfirmed);
            Assert.AreEqual(null, result.FirstBreakIndex);
        }
    }
}
