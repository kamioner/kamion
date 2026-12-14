using NUnit.Framework;
using static Game.Gameplay.CargoFit;

namespace Game.Tests.EditMode
{
    public class S24CargoFitTests
    {
        // WORKING_VALUE: synthetic loads and declarations, no vehicle or site data.
        const Feature Curtain = Feature.Pallets;
        const Feature Reefer = Feature.Pallets | Feature.Refrigeration;
        const Feature Curd = Feature.Pallets | Feature.Refrigeration;

        [Test]
        public void Augustow_PalletizedEquipmentFitsCurtain()
        {
            var result = Check(Feature.Pallets, Curtain);
            Assert.AreEqual(Verdict.Compatible, result.Status);
            Assert.IsEmpty(result.Missing);
        }

        [Test]
        public void Lapy_CurdNeedsCoolingAndFitsSyntheticReefer()
        {
            var result = Check(Curd, Curtain);
            Assert.AreEqual(Verdict.Incompatible, result.Status);
            CollectionAssert.AreEqual(new[] { Feature.Refrigeration }, result.Missing);
            var cooled = Check(Curd, Reefer);
            Assert.AreEqual(Verdict.Compatible, cooled.Status);
            Assert.IsEmpty(cooled.Missing);
        }

        [Test]
        public void Monki_LooseChipsNeedBulkBody()
        {
            var result = Check(Feature.LooseBulk, Curtain);
            Assert.AreEqual(Verdict.Incompatible, result.Status);
            CollectionAssert.AreEqual(new[] { Feature.LooseBulk }, result.Missing);
            Assert.AreEqual(Verdict.Compatible, Check(Feature.LooseBulk, Feature.LooseBulk).Status);
        }

        [Test]
        public void MissingDeclarationDiffersFromExplicitEmptySet()
        {
            var absent = Check(Curd, null);
            var empty = Check(Curd, Feature.None);
            TestContext.WriteLine($"WORKING_VALUE curd: null={absent.Status}, None={empty.Status}, missing={string.Join(", ", empty.Missing)}");
            Assert.AreEqual(Verdict.Unknown, absent.Status);
            Assert.IsEmpty(absent.Missing);
            Assert.AreEqual(Verdict.Incompatible, empty.Status);
            CollectionAssert.AreEquivalent(new[] { Feature.Pallets, Feature.Refrigeration }, empty.Missing);
        }

        [Test]
        public void UnknownRequirementsOrUnsupportedFlagsGiveNoVerdict()
        {
            Assert.AreEqual(Verdict.Unknown, Check(null, Curtain).Status);
            Assert.AreEqual(Verdict.Unknown, Check((Feature)8, Curtain).Status);
            Assert.AreEqual(Verdict.Unknown, Check(Curd, (Feature)8).Status);
        }
    }
}
