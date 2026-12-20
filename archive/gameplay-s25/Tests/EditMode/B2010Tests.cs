using System;
using Game.Gameplay;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    public class B2010Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void DeclarationIsCheckedBeforeReadingEvidence()
        {
            var unknown = ReceiptEvidenceGap.Check(null, null, null, null);
            var incompatible = ReceiptEvidenceGap.Check(CargoFit.Feature.None, null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Status);
            Assert.IsEmpty(unknown.Findings);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatible.Status);
            Assert.IsEmpty(incompatible.Findings);
        }

        [Test]
        public void DuplicatePhotoOnlyCoversItsOwnDamageAndUnknownCauseIsExplicit()
        {
            var damages = new[] { ("b", "udar"), ("A", "udar"), ("C", "inne") };
            var kinds = new[] { "foto", "akt" };
            var files = new[] { ("b", "foto"), ("b", "foto"), ("A", "akt") };
            var (status, rows) = ReceiptEvidenceGap.Check(Pallets, damages, new[] { ("udar", kinds) }, files);

            Assert.AreEqual(CargoFit.Verdict.Compatible, status);
            Assert.AreEqual(3, rows.Count);
            Assert.AreEqual("A", rows[0].DamageId);
            Assert.IsTrue(rows[0].HasRule);
            CollectionAssert.AreEqual(new[] { "foto" }, rows[0].Missing);
            Assert.AreEqual("C", rows[1].DamageId);
            Assert.AreEqual("inne", rows[1].Cause);
            Assert.IsFalse(rows[1].HasRule);
            Assert.IsEmpty(rows[1].Missing);
            Assert.AreEqual("b", rows[2].DamageId);
            Assert.IsTrue(rows[2].HasRule);
            CollectionAssert.AreEqual(new[] { "akt" }, rows[2].Missing);
            Assert.AreEqual("foto", kinds[0]);
            Assert.AreEqual("b", damages[0].Item1);
            Assert.AreEqual("b", files[0].Item1);
        }

        [Test]
        public void UsesOrdinalSetsAndKeepsCompleteDamage()
        {
            var result = ReceiptEvidenceGap.Check(Pallets, new[] { ("a", "udar"), ("A", "udar") },
                new[] { ("udar", new[] { "foto", "akt", "akt" }) },
                new[] { ("a", "foto"), ("a", "akt"), ("A", "Foto") });
            CollectionAssert.AreEqual(new[] { "akt", "foto" }, result.Findings[0].Missing);
            Assert.IsTrue(result.Findings[1].HasRule);
            Assert.IsEmpty(result.Findings[1].Missing);
        }

        [Test]
        public void RejectsInvalidReferencesAndAmbiguousDefinitions()
        {
            var damages = new[] { ("A", "udar") };
            var rules = new[] { ("udar", new[] { "foto" }) };
            var files = new[] { ("A", "foto") };
            Assert.Throws<ArgumentNullException>(() => ReceiptEvidenceGap.Check(Pallets, null, rules, files));
            Assert.Throws<ArgumentException>(() =>
                ReceiptEvidenceGap.Check(Pallets, damages, rules, new[] { ("X", "foto") }));
            Assert.Throws<ArgumentException>(() =>
                ReceiptEvidenceGap.Check(Pallets, damages, rules, new[] { ("A", " ") }));
            Assert.Throws<ArgumentException>(() =>
                ReceiptEvidenceGap.Check(Pallets, damages, new[] { rules[0], rules[0] }, files));
            Assert.Throws<ArgumentException>(() =>
                ReceiptEvidenceGap.Check(Pallets, new[] { damages[0], damages[0] }, rules, files));
        }
    }
}
