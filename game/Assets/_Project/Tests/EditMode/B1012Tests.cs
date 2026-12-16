using System;
using System.Collections.Generic;
using Game.Gameplay;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic company and offer IDs.
    public sealed class B1012Tests
    {
        [Test]
        public void RebuildingIndexKeepsEarlierDirectionAndOrder()
        {
            var source = new[]
            {
                ("A", "D", "B", true), ("B", "D", "B", true),
                ("X", "D", "B", false), ("Z", "B", "D", true)
            };
            var current = new BackhaulIndex(source);
            var first = new DepartureOffers(current, "D", "B");

            source[0] = ("C", "D", "B", true);
            source[1] = ("A", "D", "B", true);
            current = new BackhaulIndex(source);
            var second = new DepartureOffers(current, "D", "B");
            var reverse = new DepartureOffers(current, "B", "D");

            Assert.That(current.Find("D", "B"), Is.EqualTo(new[] { "C", "A" }));
            Assert.That(second.OfferIds, Is.EqualTo(new[] { "C", "A" }));
            Assert.That(reverse.OfferIds, Is.EqualTo(new[] { "Z" }));
            Assert.That(first.DeliveryCompanyId, Is.EqualTo("D"));
            Assert.That(first.BaseCompanyId, Is.EqualTo("B"));
            Assert.That(first.OfferIds, Is.EqualTo(new[] { "A", "B" }));
            if (first.OfferIds is IList<string> list)
                Assert.Throws<NotSupportedException>(() => list[0] = "C");
        }

        [Test]
        public void EmptyDepartureStaysEmptyAfterUnlock()
        {
            var first = new DepartureOffers(new BackhaulIndex(new[] { ("A", "E", "B", false) }), "E", "B");
            var second = new DepartureOffers(new BackhaulIndex(new[] { ("A", "E", "B", true) }), "E", "B");

            Assert.That(second.OfferIds, Is.EqualTo(new[] { "A" }));
            Assert.That(first.OfferIds, Is.Empty);
        }
    }
}
