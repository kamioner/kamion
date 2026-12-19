using System;
using NUnit.Framework;
using static Game.Gameplay.GlazingRackRent;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: fictional rental times and tariffs.
    public class B9015Tests
    {
        [Test]
        public void CapsApplySeparatelyAcrossRacksAndDays()
        {
            var input = new[] { new Rental("Z", 1430, 2883, 5, 7, 30),
                                new Rental("A", 1439, 1441, 0, 40, 12) };
            Assert.That(Calculate(input, out var bills, out var sum), Is.EqualTo(Status.Success));
            Assert.That(bills.Length, Is.EqualTo(2));
            Assert.That(bills[0].PaidMinutes, Is.EqualTo(1448));
            Assert.That(bills[0].PaidDays, Is.EqualTo(3));
            Assert.That(bills[0].TotalGrosze, Is.EqualTo(81));
            Assert.That(bills[1].TotalGrosze, Is.EqualTo(24));
            Assert.That(sum, Is.EqualTo(105));
        }

        [Test]
        public void MidnightReturnExcludesNextDay()
        {
            var input = new[] { new Rental("A", 1438, 1440, 1, 7, 30) };
            Assert.That(Calculate(input, out var bills, out var sum), Is.EqualTo(Status.Success));
            Assert.That(bills[0].PaidDays, Is.EqualTo(1));
            Assert.That(bills[0].PaidMinutes, Is.EqualTo(1));
            Assert.That(sum, Is.EqualTo(7));
        }

        [Test]
        public void GraceCanCrossMidnightOrCoverEntireRental()
        {
            var input = new[] { new Rental("A", 1438, 1444, 3, 5, 20),
                                new Rental("B", 1438, 1444, long.MaxValue, 5, 20) };
            Assert.That(Calculate(input, out var bills, out var sum), Is.EqualTo(Status.Success));
            Assert.That(bills[0].PaidDays, Is.EqualTo(1));
            Assert.That(bills[1].PaidDays, Is.Zero);
            Assert.That(sum, Is.EqualTo(15));
        }

        [Test]
        public void DistinguishesEmptyAndMalformedInput()
        {
            Assert.That(Calculate(null, out _, out _), Is.EqualTo(Status.InvalidInput));
            Assert.That(Calculate(Array.Empty<Rental>(), out _, out _), Is.EqualTo(Status.NoRentals));
            var valid = new Rental("A", 0, 1, 0, 1, 1);
            foreach (var bad in new[] { valid, default, new Rental(" ", 0, 1, 0, 1, 1),
                new Rental("B", -1, 1, 0, 1, 1), new Rental("B", 2, 1, 0, 1, 1),
                new Rental("B", 0, 1, -1, 1, 1), new Rental("B", 0, 1, 0, -1, 1),
                new Rental("B", 0, 1, 0, 1, -1) })
                Assert.That(Calculate(new[] { valid, bad }, out _, out _), Is.EqualTo(Status.InvalidInput));
        }

        [Test]
        public void PreservesEventOrderAndInputOnRepeat()
        {
            var input = new[] { new Rental("z", 1, 5, 2, 3, 4), new Rental("Z", 1, 2, 0, 5, 6) };
            var snapshot = (Rental[])input.Clone();
            Assert.That(Calculate(input, out var first, out var sum), Is.EqualTo(Status.Success));
            Assert.That(Calculate(input, out var second, out var again), Is.EqualTo(Status.Success));
            Assert.That(input, Is.EqualTo(snapshot));
            Assert.That(first[0].RackId, Is.EqualTo("z"));
            Assert.That(second, Is.EqualTo(first));
            Assert.That(again, Is.EqualTo(sum));
        }

        [Test]
        public void CapsBeforeMultiplicationAndRejectsOverflowAtomically()
        {
            const long max = long.MaxValue;
            var rack = new Rental("A", max - 2, max, 0, max, max);
            Assert.That(Calculate(new[] { rack }, out _, out var price), Is.EqualTo(Status.Success));
            Assert.That(price, Is.EqualTo(max));
            Assert.That(Calculate(new[] { rack, new Rental("B", 0, 1, 0, 1, 1) },
                out var bills, out var sum), Is.EqualTo(Status.Overflow));
            Assert.That(bills, Is.Empty);
            Assert.That(sum, Is.Zero);
            Assert.That(Calculate(new[] { new Rental("C", 0, max, 0, 2, max) },
                out _, out _), Is.EqualTo(Status.Overflow));
        }
    }
}
