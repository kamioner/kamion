using System;
using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.FencingInspection;
using static Game.Gameplay.FencingInspection.Condition;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE
    public class B5113Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        static readonly (string, Condition)[] Empty = Array.Empty<(string, Condition)>();

        [Test]
        public void ReinspectionReplacesDamage()
        {
            var manifest = new[] { "A", "B", "C" };
            var history = new[] { ("A", Damaged), ("A", Approved), ("B", Damaged) };
            var result = Evaluate(Pallets, manifest, history);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Status);
            CollectionAssert.AreEqual(new[] { "A" }, result.Result.Approved);
            CollectionAssert.AreEqual(new[] { "B" }, result.Result.Damaged);
            CollectionAssert.AreEqual(new[] { "C" }, result.Result.Unchecked);
        }

        [Test]
        public void LaterDamageRevokesApprovalWithoutChangingInputs()
        {
            var ids = new[] { "a", "Z" };
            var history = new[] { ("a", Approved), ("Z", Damaged), ("a", Damaged) };
            var report = Evaluate(Pallets, ids, history).Result;
            Assert.IsEmpty(report.Approved);
            CollectionAssert.AreEqual(new[] { "Z", "a" }, report.Damaged);
            Assert.IsEmpty(report.Unchecked);
            CollectionAssert.AreEqual(new[] { "a", "Z" }, ids);
            CollectionAssert.AreEqual(new[] { ("a", Approved), ("Z", Damaged), ("a", Damaged) }, history);
        }

        [Test]
        public void EmptyHistoryLeavesAllWaiting()
        {
            var report = Evaluate(Pallets, new[] { "B", "A" }, Empty).Result;
            CollectionAssert.AreEqual(new[] { "A", "B" }, report.Unchecked);
        }

        [TestCase("A")]
        [TestCase(" ")]
        [TestCase("")]
        [TestCase(null)]
        public void InvalidManifest(string id)
        {
            Assert.Throws<ArgumentException>(() => Evaluate(Pallets, new[] { "A", id }, Empty));
        }

        [Test]
        public void ForeignIdInvalidatesHistory()
        {
            Assert.Throws<ArgumentException>(() => Evaluate(Pallets, new[] { "A" },
                new[] { ("A", Approved), ("a", Damaged) }));
        }

        [Test]
        public void InvalidConditionCannotBeOverwritten()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => Evaluate(Pallets, new[] { "A" },
                new[] { ("A", (Condition)0), ("A", Approved) }));
        }

        [Test]
        public void MissingCollectionsAreInvalid()
        {
            Assert.Throws<ArgumentNullException>(() => Evaluate(Pallets, null, Empty));
            Assert.Throws<ArgumentNullException>(() => Evaluate(Pallets, new[] { "A" }, null));
        }

        [Test]
        public void MissingDeclaration()
        {
            var result = Evaluate(null, new[] { "A" }, Empty);
            Assert.AreEqual(CargoFit.Verdict.Unknown, result.Status);
            Assert.IsNull(result.Result);
        }

        [Test]
        public void MissingPalletSupport()
        {
            var result = Evaluate(CargoFit.Feature.None, new[] { "A" }, Empty);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, result.Status);
            Assert.IsNull(result.Result);
        }
    }
}
