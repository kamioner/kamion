using System;
using Game.Gameplay;
using NUnit.Framework;
using Receipt = Game.Gameplay.LibraryDropReceipt;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic copy IDs and signatures for one branch.
    public class B3312Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        private static readonly string[] Empty = Array.Empty<string>();

        [Test]
        public void SameTitleDifferentCopies()
        {
            var manifest = new[] { "title/2", "title/1" };
            var r = Receipt.Check(Pallets, manifest, new[] { "title/1" }, new[] { "title/2" });
            Assert.AreEqual(CargoFit.Verdict.Compatible, r.Fit);
            Assert.AreEqual(Receipt.Outcome.Success, r.Status);
            Assert.AreEqual(new[] { "title/1" }, r.Accepted);
            Assert.AreEqual(new[] { "title/2" }, r.Refused);
            Assert.AreEqual(new[] { "title/2" }, r.OnTruck);
            Assert.AreEqual(new[] { "title/2", "title/1" }, manifest);
        }

        [Test]
        public void AllDelivered()
        {
            var r = Receipt.Check(Pallets, new[] { "B", "A" }, new[] { "B", "A", "B" }, Empty);
            Assert.AreEqual(Receipt.Outcome.Success, r.Status);
            Assert.AreEqual(new[] { "A", "B" }, r.Accepted);
            Assert.AreEqual(Empty, r.OnTruck);
            Assert.AreEqual(Empty, r.Conflicts);
        }

        [Test]
        public void ForeignAndUnanswered()
        {
            var r = Receipt.Check(Pallets, new[] { "a", "Z", "A" }, new[] { "x", "A" }, new[] { "X", "x2" });
            Assert.AreEqual(new[] { "Z", "a" }, r.Unanswered);
            Assert.AreEqual(new[] { "X", "x", "x2" }, r.Foreign);
            Assert.AreEqual(new[] { "Z", "a" }, r.OnTruck);
            Assert.AreEqual(Empty, r.Refused);
        }

        [Test]
        public void OppositeSignatures()
        {
            var r = Receipt.Check(Pallets, new[] { "A", "B" }, new[] { "B", "A", "C" }, new[] { "B", "C" });
            Assert.AreEqual(Receipt.Outcome.NoSolution, r.Status);
            Assert.AreEqual(new[] { "B", "C" }, r.Conflicts);
            Assert.AreEqual(new[] { "C" }, r.Foreign);
            Assert.AreEqual(new[] { "A" }, r.Accepted);
            Assert.AreEqual(Empty, r.Refused);
            Assert.AreEqual(Empty, r.Unanswered);
            Assert.AreEqual(new[] { "B" }, r.OnTruck);
        }

        [Test]
        public void InvalidInput()
        {
            var invalid = Receipt.Outcome.InvalidData;
            Assert.AreEqual(invalid, Receipt.Check(Pallets, null, Empty, Empty).Status);
            Assert.AreEqual(invalid, Receipt.Check(Pallets, new[] { "A", "A" }, Empty, Empty).Status);
            Assert.AreEqual(invalid, Receipt.Check(Pallets, new[] { "" }, Empty, Empty).Status);
            Assert.AreEqual(invalid, Receipt.Check(Pallets, Empty, new[] { " " }, Empty).Status);
            Assert.AreEqual(invalid, Receipt.Check(Pallets, Empty, Empty, new string[] { null }).Status);
        }

        [Test]
        public void MissingDeclaration()
        {
            var r = Receipt.Check(null, null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, r.Fit);
            Assert.AreEqual(Receipt.Outcome.NotEvaluated, r.Status);
        }

        [Test]
        public void NoPallets()
        {
            var r = Receipt.Check(CargoFit.Feature.None, new[] { "A" }, new[] { "A" }, Empty);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, r.Fit);
            Assert.AreEqual(Receipt.Outcome.NotEvaluated, r.Status);
            Assert.AreEqual(Empty, r.Accepted);
        }
    }
}
