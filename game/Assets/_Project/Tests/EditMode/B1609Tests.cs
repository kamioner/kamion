using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.PalletStackSupport;

namespace Game.Tests.EditMode
{
    public class B1609Tests
    {
        // WORKING_VALUE, bottom first
        private static readonly Pallet A = new Pallet("A", 80, 100, true);
        private static readonly Pallet B = new Pallet("B", 60, 50, false);
        private static readonly Pallet C = new Pallet("C", 50, 0, false);
        private const CargoFit.Feature Equipped = CargoFit.Feature.Pallets;

        [Test]
        public void ChecksEquipmentBeforeReadingStack()
        {
            foreach (var stack in new[] { null, new[] { A, B, C } })
            {
                var unknown = Check(null, stack);
                var missing = Check(CargoFit.Feature.None, stack);
                Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Status);
                Assert.AreEqual(CargoFit.Verdict.Incompatible, missing.Status);
                Assert.IsEmpty(unknown.Loads);
                Assert.IsEmpty(missing.Loads);
            }
        }

        [Test]
        public void CombinedLoadExceedsBottomLimitAndMiddleForbidsStackingAtExactLimit()
        {
            var stack = new[] { A, B, C };
            Assert.IsFalse(Check(Equipped, new[] { A, B }).Loads[0].Overloaded);
            Assert.IsFalse(Check(Equipped, new[] { A, C }).Loads[0].Overloaded);
            var (status, loads) = Check(Equipped, stack);
            Assert.AreEqual(CargoFit.Verdict.Compatible, status);
            Assert.AreEqual(3, loads.Count);
            AssertLoad(loads[0], "A", 110, true, false);
            AssertLoad(loads[1], "B", 50, false, true);
            AssertLoad(loads[2], "C", 0, false, false);
            CollectionAssert.AreEqual(new[] { A, B, C }, stack);
        }

        private static void AssertLoad(Load row, string id, long kg, bool overloaded, bool forbidden)
        {
            Assert.AreEqual(id, row.Id);
            Assert.AreEqual(kg, row.AboveKg);
            Assert.AreEqual(overloaded, row.Overloaded);
            Assert.AreEqual(forbidden, row.StackingViolation);
        }

        [Test]
        public void ReportsBothViolationsOnOnePallet()
        {
            var result = Check(Equipped, new[] { new Pallet("D", 1, 0, false), C });
            AssertLoad(result.Loads[0], "D", 50, true, true);
        }

        [Test]
        public void RejectsInvalidStacksAndOverflow()
        {
            Assert.Throws<ArgumentNullException>(() => Check(Equipped, null));
            Assert.Throws<ArgumentException>(() => Check(Equipped, Array.Empty<Pallet>()));
            Assert.Throws<ArgumentException>(() => Check(Equipped, new[] { A, A }));
            Assert.Throws<ArgumentException>(() => Check(Equipped, new[] { new Pallet(" ", 1, 0, true) }));
            Assert.Throws<ArgumentOutOfRangeException>(() => Check(Equipped, new[] { new Pallet("D", 0, 0, true) }));
            Assert.Throws<ArgumentOutOfRangeException>(() => Check(Equipped, new[] { new Pallet("D", 1, -1, true) }));
            Assert.Throws<OverflowException>(() => Check(Equipped, new[] { A, new Pallet("D", long.MaxValue, 0, true), C }));
        }
    }
}
