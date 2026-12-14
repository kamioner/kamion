using System.Linq;
using Game.Gameplay;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    public sealed class Wave18BackhaulIndexTests
    {
        // WORKING_VALUE: synthetic companies, locations, offers and prices in PLN.
        [Test]
        public void OnlyUnlockedReturnToSelectedBaseSurvivesIdenticalNames()
        {
            var a = new CompanyDirectory.Gate("region", "A", "1", "Baza", 0, 0, 0);
            var c = new CompanyDirectory.Gate("region", "C", "1", "Baza", 1, 0, 0);
            var offers = new (string Id, string From, string To, bool Unlocked, int Pln, bool Reserved)[]
            {
                ("ab", "A", "B", true, 100, false),
                ("ba", "B", "A", true, 200, false),
                ("ca", "C", "A", true, 300, false),
                ("locked", "B", "A", false, 400, false)
            };
            var before = offers.ToArray();
            var index = new BackhaulIndex(offers.Select(o => (o.Id, o.From, o.To, o.Unlocked)));

            Assert.That(a.CompanyName, Is.EqualTo(c.CompanyName));
            Assert.That(index.Find("B", a.CompanyId), Is.EqualTo(new[] { "ba" }));
            Assert.That(index.Find("B", c.CompanyId), Is.Empty);
            Assert.That(index.Find("B", a.CompanyId), Is.EqualTo(new[] { "ba" }));
            Assert.That(offers, Is.EqualTo(before));
        }

        [Test]
        public void ExactIdsPreserveAllMatchingOffersInInputOrder()
        {
            var index = new BackhaulIndex(new[]
            {
                ("second", "B", "A", true),
                ("other", "b", "A", true),
                ("first", "B", "A", true)
            });
            Assert.That(index.Find("B", "A"), Is.EqualTo(new[] { "second", "first" }));
            Assert.That(index.Find("B", "a"), Is.Empty);
        }
    }
}
