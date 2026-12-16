using System.Linq;
using Game.Gameplay;
using NUnit.Framework;
using F = Game.Gameplay.CargoFit.Feature;
using V = Game.Gameplay.CargoFit.Verdict;

namespace Game.Tests.EditMode
{
    public class B1405Tests
    {
        static (string Id, F? Required)[] Offers() => new (string, F?)[]
        {
            ("mleko", F.Refrigeration), ("palety-chlodzone", F.Pallets | F.Refrigeration),
            ("gotowe", F.None), ("brak", null), ("bit", (F)8), ("jogurt", F.Refrigeration)
        };

        [Test]
        public void None_AddsOnlyOneFeatureAtATime_WithoutChangingInput()
        {
            var offers = Offers();
            var snapshot = offers.ToArray();
            var result = CargoUpgradeReach.Evaluate(F.None, offers);

            Assert.That(result.DeclarationKnown, Is.True);
            Assert.That(result.Baseline.Select(b => b.Status), Is.EqualTo(new[]
                { V.Incompatible, V.Incompatible, V.Compatible, V.Unknown, V.Unknown, V.Incompatible }));
            Assert.That(result.Upgrades.Select(u => u.Added),
                Is.EquivalentTo(new[] { F.Pallets, F.Refrigeration, F.LooseBulk }));
            Assert.That(result.Upgrades.Sum(u => u.OfferIds.Count), Is.EqualTo(2));
            Assert.That(result.Upgrades.Single(u => u.Added == F.Refrigeration).OfferIds,
                Is.EqualTo(new[] { "mleko", "jogurt" }));
            Assert.That(offers, Is.EqualTo(snapshot));
        }

        [Test]
        public void UnknownDeclaration_CannotPredictUpgrades()
        {
            foreach (F? unknown in new F?[] { null, (F)9 })
            {
                var result = CargoUpgradeReach.Evaluate(unknown, Offers());
                Assert.That(result.DeclarationKnown, Is.False);
                Assert.That(result.Upgrades, Is.Empty);
                Assert.That(result.Baseline.All(b => b.Status == V.Unknown), Is.True);
            }
        }

        [Test]
        public void ExistingPallets_KeepFirstMatchingOrderAndUniqueIds()
        {
            var offers = Offers();
            var result = CargoUpgradeReach.Evaluate(F.Pallets, offers.Append(offers[0]).ToArray());
            Assert.That(result.Upgrades.Select(u => u.Added),
                Is.EquivalentTo(new[] { F.Refrigeration, F.LooseBulk }));
            Assert.That(result.Upgrades.Single(u => u.Added == F.Refrigeration).OfferIds,
                Is.EqualTo(new[] { "mleko", "palety-chlodzone", "jogurt" }));
        }

        [Test]
        public void AllFeaturesKnown_NoUpgradesLeft()
        {
            var result = CargoUpgradeReach.Evaluate(F.Pallets | F.Refrigeration | F.LooseBulk, Offers());
            Assert.That(result.DeclarationKnown, Is.True);
            Assert.That(result.Upgrades, Is.Empty);
        }
    }
}
