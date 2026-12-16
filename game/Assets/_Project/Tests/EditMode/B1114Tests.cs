using Game.Gameplay;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    public class B1114Tests
    {
        [Test]
        public void GroupsByFuelShortfallInInputOrderKeepingVariantsOfOneOffer()
        {
            // WORKING_VALUE
            var result = new OfferBreakEvenList(new[]
            {
                ("A", "z", OfferMargin.Calculate(99.99m, 80, 20, 20, 5)),
                ("A", "y", OfferMargin.Calculate(101m, 80, 20, 20, 5)),
                ("B", "x", OfferMargin.Calculate(120m, 80, 20, null, 5)),
                ("A", "c", OfferMargin.Calculate(100m, 80, 20, 20, 5)),
                ("B", "b", OfferMargin.Calculate(90m, 80, 20, 20, 5)),
                ("A", "a", OfferMargin.Calculate(100m, 80, 20, null, 5))
            });

            Assert.That(result.Covered, Is.EqualTo(new[] { ("A", "y"), ("A", "c") }));
            Assert.That(result.Deficit, Is.EqualTo(new[] { ("A", "z", 0.01m), ("B", "b", 10m) }));
            Assert.That(result.Unpriced, Is.EqualTo(new[] { ("B", "x"), ("A", "a") }));
        }
    }
}
