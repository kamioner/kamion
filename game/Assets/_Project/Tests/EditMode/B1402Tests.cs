using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.CargoFit;

namespace Game.Tests.EditMode
{
    public class B1402Tests
    {
        // WORKING_VALUE: synthetic declarations and offers.
        const Feature Invalid = Feature.Pallets | (Feature)8;
        readonly (string Id, Feature? Required)[] offers =
        {
            ("P", Feature.Pallets), ("L", Feature.LooseBulk), ("U", null)
        };

        [Test]
        public void PalletsToBulk_SeparatesChangesAndMissingRequirements()
        {
            var result = TrailerSwapImpact.Compare(offers, Feature.Pallets, Feature.LooseBulk);
            CollectionAssert.AreEqual(new[] { "L" }, result.Gained);
            CollectionAssert.AreEqual(new[] { "P" }, result.Lost);
            CollectionAssert.AreEqual(new[] { "U" }, result.Unknown);
        }

        [Test]
        public void StableGroups_SkipUnchangedVerdictsAndPreserveInput()
        {
            var input = new (string Id, Feature? Required)[]
            {
                ("Z", Feature.LooseBulk), ("Y", Feature.Pallets), ("X", null),
                ("A", Feature.LooseBulk), ("B", Feature.Pallets), ("C", Invalid),
                ("D", Feature.None), ("E", Feature.Pallets | Feature.LooseBulk)
            };
            var snapshot = (System.Array)input.Clone();
            var result = TrailerSwapImpact.Compare(input, Feature.Pallets, Feature.LooseBulk);
            CollectionAssert.AreEqual(new[] { "Z", "A" }, result.Gained);
            CollectionAssert.AreEqual(new[] { "Y", "B" }, result.Lost);
            CollectionAssert.AreEqual(new[] { "X", "C" }, result.Unknown);
            CollectionAssert.AreEqual(snapshot, input);
        }

        [Test]
        public void None_IsExplicitlyEmpty()
        {
            var add = TrailerSwapImpact.Compare(offers, Feature.None, Feature.Pallets);
            var remove = TrailerSwapImpact.Compare(offers, Feature.LooseBulk, Feature.None);
            CollectionAssert.AreEqual(new[] { "P" }, add.Gained);
            Assert.IsEmpty(add.Lost);
            Assert.IsEmpty(remove.Gained);
            CollectionAssert.AreEqual(new[] { "L" }, remove.Lost);
            CollectionAssert.AreEqual(new[] { "U" }, add.Unknown);
            CollectionAssert.AreEqual(new[] { "U" }, remove.Unknown);
        }

        [TestCase(null, Feature.LooseBulk)]
        [TestCase(Feature.Pallets, Invalid)]
        [TestCase(Invalid, Feature.Pallets)]
        [TestCase(Feature.LooseBulk, null)]
        public void UnknownOnEitherSide_PreventsDefiniteChanges(Feature? before, Feature? after)
        {
            var result = TrailerSwapImpact.Compare(offers, before, after);
            Assert.IsEmpty(result.Gained);
            Assert.IsEmpty(result.Lost);
            CollectionAssert.AreEqual(new[] { "P", "L", "U" }, result.Unknown);
        }
    }
}
