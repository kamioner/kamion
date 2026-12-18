using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.ExhibitEdition;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE
    public class B2901Tests
    {
        private const CargoFit.Feature P = CargoFit.Feature.Pallets;

        [Test]
        public void SelectsRichestAvailableAndCountsDistinctIds()
        {
            var variants = new[]
            {
                new Variant("A", new[] {"x","x","x"}, new[] {"s"}),
                new Variant("B", new[] {"x","y"}, new[] {"t","s","t"}),
                new Variant("C", new[] {"x","y","z"}, new[] {"u"})
            };
            var result = ExhibitEdition.Select(P, variants, new[] {"s","t"});
            Assert.AreEqual(Outcome.Selected, result.Status);
            Assert.AreEqual("B", result.Id);
            CollectionAssert.AreEqual(new[] {"t","s"}, result.Crates);
        }

        [Test]
        public void SharedCrateAndOrdinalTie()
        {
            var variants = new[]
            {
                new Variant("a", new[] {"x"}, new[] {"s","w"}),
                new Variant("Z", new[] {"y"}, new[] {"t","w"})
            };
            var missing = ExhibitEdition.Select(P, variants, new[] {"s","t"});
            Assert.AreEqual(Outcome.NoSolution, missing.Status);
            Assert.IsNull(missing.Id);
            Assert.IsEmpty(missing.Crates);
            var tie = ExhibitEdition.Select(P, variants, new[] {"s","t","w"});
            Assert.AreEqual("Z", tie.Id);
            CollectionAssert.AreEqual(new[] {"t","w"}, tie.Crates);
        }

        [Test]
        public void InvalidIdEvenInUnavailableVariant()
        {
            var bad = new Variant("A", new[] {" "}, new[] {"u"});
            Assert.AreEqual(Outcome.InvalidInput,
                ExhibitEdition.Select(P, new[] {bad}, new[] {"s"}).Status);
        }

        [Test]
        public void ChecksDeclarationBeforeInputs()
        {
            Assert.AreEqual(Outcome.Unknown, ExhibitEdition.Select(null, null, null).Status);
            Assert.AreEqual(Outcome.Incompatible, ExhibitEdition.Select(CargoFit.Feature.None, null, null).Status);
            Assert.AreEqual(Outcome.InvalidInput, ExhibitEdition.Select(P, null, null).Status);
        }
    }
}
