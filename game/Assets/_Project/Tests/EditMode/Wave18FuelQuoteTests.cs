using Game.Gameplay;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    public class Wave18FuelQuoteTests
    {
        // WORKING_VALUE: synthetic volumes in litres and prices in PLN per litre.
        [Test]
        public void ExcessRequest_UsesOnlyFreeSpaceAtEachSuppliedPrice()
        {
            var first = FuelQuote.Calculate(100, 99.75, 20, 6.51m).Value;
            var second = FuelQuote.Calculate(100, 99.75, 20, 7.23m).Value;

            Assert.That(first.AddedLitres, Is.EqualTo(0.25));
            Assert.That(first.CostPln, Is.EqualTo(1.6275m));
            Assert.That(second.AddedLitres, Is.EqualTo(0.25));
            Assert.That(second.CostPln, Is.EqualTo(1.8075m));
        }

        [Test]
        public void RequestBelowFreeSpace_UsesRequestedLitres()
        {
            var quote = FuelQuote.Calculate(100, 50, 2, 6.51m).Value;

            Assert.That(quote.AddedLitres, Is.EqualTo(2));
            Assert.That(quote.CostPln, Is.EqualTo(13.02m));
        }

        [Test]
        public void FullTank_ReturnsZeroLitresAndCost()
        {
            var quote = FuelQuote.Calculate(100, 100, 20, 6.51m).Value;

            Assert.That(quote.AddedLitres, Is.Zero);
            Assert.That(quote.CostPln, Is.Zero);
        }

        [Test]
        public void MissingPrice_ReturnsNoQuote()
        {
            Assert.That(FuelQuote.Calculate(100, 99.75, 20, null), Is.Null);
        }
    }
}
