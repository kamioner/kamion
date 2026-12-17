using System;
using NUnit.Framework;
using R = Game.Gameplay.ReceiptReturnLoad;
using D = Game.Gameplay.ReceiptReturnLoad.Decision;
using F = Game.Gameplay.CargoFit.Feature;

namespace Game.Tests.EditMode
{
    // Dane scenariuszy WORKING_VALUE.
    public class B2012Tests
    {
        [TestCase(950, 4, D.ExceedsLimits, -50, 2)]
        [TestCase(900, 6, D.Fits, 0, 0)]
        [TestCase(800, 7, D.ExceedsLimits, 100, -1)]
        public void WholeGroup(int kg, int slots, D decision, int remainingKg, int remainingSlots)
        {
            var group = new[] { new R.Pallet("A", 60, 1), new R.Pallet("a", 40, 1) };
            Assert.That(R.Check(null, kg, slots, 1000, 8, group),
                Is.EqualTo((D.Unknown, (long?)null, (int?)null)));
            Assert.That(R.Check(F.None, kg, slots, 1000, 8, group),
                Is.EqualTo((D.Incompatible, (long?)null, (int?)null)));
            var result = R.Check(F.Pallets, kg, slots, 1000, 8, group);
            Assert.That(result, Is.EqualTo((decision, (long?)remainingKg, (int?)remainingSlots)));
            Assert.That(group[0].Id, Is.EqualTo("A"));
            Assert.That(group[1].Id, Is.EqualTo("a"));
            Array.Reverse(group);
            Assert.That(R.Check(F.Pallets, kg, slots, 1000, 8, group), Is.EqualTo(result));
            Assert.That(group[0].Id, Is.EqualTo("a"));
        }

        [Test]
        public void DeclarationPrecedesValidation()
        {
            Assert.That(R.Check((F)8, -1, -1, -1, -1, null).Status, Is.EqualTo(D.Unknown));
            Assert.That(R.Check(F.None, -1, -1, -1, -1, null).Status, Is.EqualTo(D.Incompatible));
        }

        [Test]
        public void CountsSlotsAndKeepsExistingOverload()
        {
            var group = new[] { new R.Pallet("P", 1, 2) };
            Assert.That(R.Check(F.Pallets, 0, 0, 10, 5, group), Is.EqualTo((D.Fits, (long?)9, (int?)3)));
            Assert.That(R.Check(F.Pallets, 11, 6, 10, 5, Array.Empty<R.Pallet>()),
                Is.EqualTo((D.ExceedsLimits, (long?)(-1), (int?)(-1))));
        }

        [Test]
        public void InvalidDataAndOverflowHaveNoBalance()
        {
            void Verify(D status, long kg, int slots, params R.Pallet[] group)
            {
                Assert.That(R.Check(F.Pallets, kg, slots, 10, 5, group),
                    Is.EqualTo((status, (long?)null, (int?)null)));
            }

            var p = new R.Pallet("P", 1, 2);
            Verify(D.InvalidInput, -1, 0, p);
            Verify(D.InvalidInput, 0, 0, null);
            Verify(D.InvalidInput, 0, 0, p, p);
            Verify(D.InvalidInput, long.MaxValue, 0, p, new R.Pallet(" ", 1, 1));
            Verify(D.InvalidInput, 0, 0, new R.Pallet("X", 0, 1));
            Verify(D.InvalidInput, 0, 0, new R.Pallet("X", 1, -1));
            Verify(D.Overflow, long.MaxValue, 0, p);
            Verify(D.Overflow, 0, int.MaxValue, p);
        }
    }
}
