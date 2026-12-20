using System;
using Game.Gameplay;
using NUnit.Framework;
using R = Game.Gameplay.PuppetHeadsetPeak.Reservation;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: fictional venue and bookings.
    public class B11006Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        private static readonly (string, long)[] Stock = { ("S", 4), ("L", 3), ("M", 8) };

        [Test]
        public void PeakAndExtraBySize()
        {
            var result = PuppetHeadsetPeak.Calculate(Pallets, Stock, new[]
            {
                new R("show", "S", 1440, 1490, 5),
                new R("large", "L", 1440, 1460, 2),
                new R("trial", "S", 1430, 1450, 3),
                new R("late", "S", 1500, 1510, 6)
            });
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Status);
            Assert.AreEqual(3, result.Rows.Count);
            Assert.AreEqual(("L", 2L, 0L), result.Rows[0]);
            Assert.AreEqual(("M", 0L, 0L), result.Rows[1]);
            Assert.AreEqual(("S", 8L, 4L), result.Rows[2]);
        }

        [Test]
        public void ReturnPrecedesIssueEvenAtCapacity()
        {
            var result = PuppetHeadsetPeak.Calculate(Pallets, Stock, new[]
            {
                new R("a", "S", 10, long.MaxValue, 7),
                new R("z", "S", 0, 10, long.MaxValue)
            });
            Assert.AreEqual(("S", long.MaxValue, long.MaxValue - 4), result.Rows[2]);
        }

        [Test]
        public void RejectsInvalidBookingsAndStock()
        {
            void Reject(params R[] bookings) =>
                Assert.Throws<ArgumentException>(() => PuppetHeadsetPeak.Calculate(Pallets, Stock, bookings));
            var valid = new R("x", "S", 0, 1, 1);
            Reject(valid, valid);
            Reject(new R(" ", "S", 0, 1, 1));
            Reject(new R("x", "s", 0, 1, 1));
            Reject(new R("x", "S", -1, 1, 1));
            Reject(new R("x", "S", 1, 1, 1));
            Reject(new R("x", "S", 0, 1, 0));
            Assert.Throws<ArgumentException>(() => PuppetHeadsetPeak.Calculate(Pallets,
                new[] { ("S", -1L) }, new[] { valid }));
            Assert.Throws<ArgumentException>(() => PuppetHeadsetPeak.Calculate(Pallets,
                new[] { ("S", 1L), ("S", 2L) }, new[] { valid }));
            Assert.Throws<ArgumentNullException>(() => PuppetHeadsetPeak.Calculate(Pallets, Stock, null));
        }

        [Test]
        public void DetectsOverflow()
        {
            Assert.Throws<OverflowException>(() => PuppetHeadsetPeak.Calculate(Pallets, Stock,
                new[] { new R("a", "S", 0, 2, long.MaxValue), new R("b", "S", 1, 2, 1) }));
        }

        [Test]
        public void CargoCheckPrecedesValidation()
        {
            var unknown = PuppetHeadsetPeak.Calculate(null, null, null);
            var incompatible = PuppetHeadsetPeak.Calculate(CargoFit.Feature.None, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Status);
            Assert.IsNull(unknown.Rows);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatible.Status);
            Assert.IsNull(incompatible.Rows);
        }

        [Test]
        public void RepeatableWithoutReorderingInput()
        {
            var bookings = new[] { new R("z", "S", 5, 6, 8), new R("a", "S", 0, 5, 7) };
            var first = PuppetHeadsetPeak.Calculate(Pallets, Stock, bookings);
            var second = PuppetHeadsetPeak.Calculate(Pallets, Stock, bookings);
            Assert.AreEqual(("S", 8L, 4L), first.Rows[2]);
            Assert.AreEqual(first.Rows.Count, second.Rows.Count);
            for (int i = 0; i < first.Rows.Count; i++)
                Assert.AreEqual(first.Rows[i], second.Rows[i]);
            Assert.AreEqual("z", bookings[0].Id);
            Assert.AreEqual("S", Stock[0].Item1);
        }
    }
}
