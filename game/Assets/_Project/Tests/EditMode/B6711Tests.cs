using System;
using System.Linq;
using Game.Gameplay;
using NUnit.Framework;
using Receipt = Game.Gameplay.BowlingSetterReceipt;
using Kind = Game.Gameplay.BowlingSetterReceipt.ScanKind;
using Feature = Game.Gameplay.CargoFit.Feature;

namespace Game.Tests
{
    // WORKING_VALUE: synthetic hall, serials and scan sequences.
    public sealed class B6711Tests
    {
        private const Feature Pallets = Feature.Pallets;

        [Test]
        public void CompleteDelivery()
        {
            var check = Receipt.Check(Pallets | Feature.Refrigeration, "H",
                new[] { "A", "B" }, new[] { "B", "A" });
            Assert.AreEqual(CargoFit.Verdict.Compatible, check.Status);
            Assert.AreEqual("H", check.Result.HallId);
            Assert.AreEqual(2, check.Result.AcceptedCount);
            Assert.AreEqual(0, check.Result.Missing.Count);
            Assert.IsTrue(check.Result.Events.SequenceEqual(new[] { ("B", Kind.Accepted), ("A", Kind.Accepted) }));
        }

        [Test]
        public void RepeatForeignAndExpectedWithoutDoubleCredit()
        {
            var manifest = new[] { "a", "Z", "A" };
            var scans = new[] { "X", "A", "X", "A", "X" };
            var first = Receipt.Check(Pallets, "H", manifest, scans).Result;
            var again = Receipt.Check(Pallets, "H", manifest, scans).Result;
            Assert.AreEqual(1, first.AcceptedCount);
            Assert.IsTrue(first.Missing.SequenceEqual(new[] { "Z", "a" }));
            Assert.IsTrue(first.Events.SequenceEqual(new[] {
                ("X", Kind.Foreign), ("A", Kind.Accepted), ("X", Kind.Repeated),
                ("A", Kind.Repeated), ("X", Kind.Repeated) }));
            Assert.IsTrue(first.Events.SequenceEqual(again.Events));
            Assert.IsTrue(first.Missing.SequenceEqual(again.Missing));
            Assert.AreEqual(first.AcceptedCount, again.AcceptedCount);
            Assert.IsTrue(manifest.SequenceEqual(new[] { "a", "Z", "A" }));
            Assert.IsTrue(scans.SequenceEqual(new[] { "X", "A", "X", "A", "X" }));
        }

        [Test]
        public void NoScansLeavesAllMissing()
        {
            var result = Receipt.Check(Pallets, "H", new[] { "B", "A" }, Array.Empty<string>()).Result;
            Assert.AreEqual(0, result.AcceptedCount);
            Assert.AreEqual(0, result.Events.Count);
            Assert.IsTrue(result.Missing.SequenceEqual(new[] { "A", "B" }));
        }

        [Test]
        public void CargoGatePrecedesOperation()
        {
            foreach (Feature? declaration in new Feature?[] { null, (Feature)8, Feature.None, Feature.LooseBulk })
            {
                var check = Receipt.Check(declaration, null, null, null);
                var expected = declaration == Feature.None || declaration == Feature.LooseBulk
                    ? CargoFit.Verdict.Incompatible : CargoFit.Verdict.Unknown;
                Assert.AreEqual(expected, check.Status);
                Assert.IsNull(check.Result);
            }
        }

        [Test]
        public void RejectInvalidDefinitions()
        {
            var ids = new[] { "A" };
            Assert.Throws<ArgumentNullException>(() => Receipt.Check(Pallets, "H", null, ids));
            Assert.Throws<ArgumentNullException>(() => Receipt.Check(Pallets, "H", ids, null));
            Assert.Throws<ArgumentException>(() => Receipt.Check(Pallets, " ", ids, ids));
            Assert.Throws<ArgumentException>(() => Receipt.Check(Pallets, "H", Array.Empty<string>(), ids));
            Assert.Throws<ArgumentException>(() => Receipt.Check(Pallets, "H", new[] { "A", "A" }, ids));
            Assert.Throws<ArgumentException>(() => Receipt.Check(Pallets, "H", new[] { "" }, ids));
        }

        [Test]
        public void RejectBlankReadAfterValidScan()
        {
            foreach (string blank in new[] { null, "", "  " })
                Assert.Throws<ArgumentException>(() =>
                    Receipt.Check(Pallets, "H", new[] { "A" }, new[] { "A", blank }));
        }
    }
}
