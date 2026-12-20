using NUnit.Framework;
using Game.Gameplay;
using Radio = Game.Gameplay.BirdingRadioPeak;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: fictional patrol reservations and base inventory.
    public class B10706Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void IndependentPeaksAreOrdinalAndRepeatableWithoutInputChanges()
        {
            var stock = new[] { ("a", 9L), ("Z", 3L), ("B", 0L) };
            var bookings = new[] {
                ("p2", "Z", 1440L, 1460L, 4L),
                ("p1", "Z", 1430L, 1450L, 2L),
                ("p3", "a", 1440L, 1460L, 7L)
            };
            var originalStock = stock.Clone();
            var originalBookings = bookings.Clone();
            var first = Radio.Calculate(Pallets, stock, bookings);
            Assert.That(first.Fit, Is.EqualTo(CargoFit.Verdict.Compatible));
            Assert.That(first.State, Is.EqualTo(Radio.Status.Ok));
            Assert.That(first.Bands, Is.EqualTo(new[] {
                ("B", 0L, 0L), ("Z", 6L, 3L), ("a", 7L, 0L)
            }));
            Assert.That(Radio.Calculate(Pallets, stock, bookings).Bands, Is.EqualTo(first.Bands));
            Assert.That(stock, Is.EqualTo(originalStock));
            Assert.That(bookings, Is.EqualTo(originalBookings));
        }

        [Test]
        public void ReturnPrecedesIssueEvenWhenIssueIdSortsFirst()
        {
            var result = Radio.Calculate(Pallets, new[] { ("A", 4L) }, new[] {
                ("a", "A", 10L, 20L, 4L), ("z", "A", 0L, 10L, 3L)
            });
            Assert.That(result.Bands, Is.EqualTo(new[] { ("A", 4L, 0L) }));
        }

        [Test]
        public void CargoGatePrecedesInputValidation()
        {
            var unknown = Radio.Calculate(null, null, null);
            Assert.That(unknown.Fit, Is.EqualTo(CargoFit.Verdict.Unknown));
            Assert.That(unknown.State, Is.EqualTo(Radio.Status.Unknown));
            Assert.That(unknown.Bands, Is.Null);
            var blocked = Radio.Calculate(CargoFit.Feature.None, null, null);
            Assert.That(blocked.Fit, Is.EqualTo(CargoFit.Verdict.Incompatible));
            Assert.That(blocked.State, Is.EqualTo(Radio.Status.Infeasible));
            Assert.That(blocked.Bands, Is.Null);
        }

        [Test]
        public void InvalidInputsNeverProducePartialResults()
        {
            var stock = new[] { ("A", 1L) };
            var valid = ("p", "A", 0L, 2L, 1L);
            foreach (var bad in new[] {
                valid, (" ", "A", 0L, 1L, 1L), ("q", "a", 0L, 1L, 1L),
                ("q", "A", -1L, 1L, 1L), ("q", "A", 2L, 2L, 1L),
                ("q", "A", 0L, 1L, 0L), ("q", "A", 1L, 2L, long.MaxValue)
            })
            {
                var result = Radio.Calculate(Pallets, stock, new[] { valid, bad });
                Assert.That(result.State, Is.EqualTo(Radio.Status.InvalidData));
                Assert.That(result.Bands, Is.Null);
            }
            Assert.That(Radio.Calculate(Pallets, null, null).State, Is.EqualTo(Radio.Status.InvalidData));
            Assert.That(Radio.Calculate(Pallets, new[] { stock[0], stock[0] }, new[] { valid }).State,
                Is.EqualTo(Radio.Status.InvalidData));
            Assert.That(Radio.Calculate(Pallets, new[] { ("A", -1L) }, new[] { valid }).State,
                Is.EqualTo(Radio.Status.InvalidData));
        }
    }
}
