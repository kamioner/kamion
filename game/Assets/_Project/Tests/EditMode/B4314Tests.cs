using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.StageFreightDeposit;
using static Game.Gameplay.StageFreightDeposit.Condition;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: sample deposits and estimates in grosze.
    public class B4314Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        private static void Reject(Result result, Status expected = Status.InvalidData)
        {
            Assert.AreEqual(expected, result.Status);
            Assert.IsNull(result.RefundGr);
            Assert.IsNull(result.DeductionGr);
        }

        [Test]
        public void MixedReturnsConserveTotalAndKeepInputOrder()
        {
            var items = new[]
            {
                new Item("z", 500, Returned),
                new Item("a", 200, Missing),
                new Item("A", 300, Damaged, 70),
                new Item("b", 100, Damaged, 900)
            };
            var original = (Item[])items.Clone();
            var result = Settle(Pallets | CargoFit.Feature.Refrigeration, items);
            Assert.AreEqual(Status.Settled, result.Status);
            Assert.AreEqual(730L, result.RefundGr);
            Assert.AreEqual(370L, result.DeductionGr);
            Assert.AreEqual(1100L, result.RefundGr + result.DeductionGr);
            CollectionAssert.AreEqual(original, items);
        }

        [Test]
        public void ExactLimitAndZeroEstimateAreValid()
        {
            var result = Settle(Pallets, new[]
            {
                new Item("a", long.MaxValue, Damaged, 0),
                new Item("b", 0, Missing)
            });
            Assert.AreEqual(Status.Settled, result.Status);
            Assert.AreEqual(long.MaxValue, result.RefundGr);
            Assert.AreEqual(0L, result.DeductionGr);
        }

        [Test]
        public void MissingEstimateDiscardsPartialTotals()
        {
            Reject(Settle(Pallets, new[] { new Item("a", 25, Returned), new Item("b", 10, Damaged) }));
            Reject(Settle(Pallets, new[] { new Item("a", 0, Damaged) }));
        }

        [Test]
        public void OverflowEvenWhenBothPartsFit()
        {
            Reject(Settle(Pallets, new[] { new Item("a", long.MaxValue, Missing), new Item("b", 1, Returned) }));
        }

        [Test]
        public void InvalidDefinitions()
        {
            Reject(Settle(Pallets, null));
            Reject(Settle(Pallets, System.Array.Empty<Item>()));
            Reject(Settle(Pallets, new[] { new Item("a", 2, Returned), new Item("a", 1, Missing) }));
            Reject(Settle(Pallets, new[] { new Item(null, 1, Returned) }));
            Reject(Settle(Pallets, new[] { new Item("", 1, Returned) }));
            Reject(Settle(Pallets, new[] { new Item(" ", 1, Returned) }));
            Reject(Settle(Pallets, new[] { new Item("a", -1, Returned) }));
            Reject(Settle(Pallets, new[] { new Item("a", 1, Damaged, -1) }));
            Reject(Settle(Pallets, new[] { new Item("a", 1, (Condition)99) }));
        }

        [Test]
        public void UnknownDeclarationPrecedesValidation()
        {
            Reject(Settle(null, null), Status.Unknown);
            Reject(Settle((CargoFit.Feature)128, null), Status.Unknown);
        }

        [Test]
        public void NoPalletsPrecedesValidation()
        {
            Reject(Settle(CargoFit.Feature.None, null), Status.Incompatible);
            Reject(Settle(CargoFit.Feature.LooseBulk, null), Status.Incompatible);
        }
    }
}
