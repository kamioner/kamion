using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.ParquetCrate;

namespace Game.Tests.EditMode
{
    public class B4905Tests
    {
        // WORKING_VALUE: wszystkie przykłady, mm i g.
        const CargoFit.Feature Ready = CargoFit.Feature.Pallets;
        static readonly Package Box = new Package(600, 200, 50, 1000);

        static Pallet Deck(string id, long grams = 12000, int height = 200) =>
            new Pallet(id, 1200, 600, 100, height, grams);

        static void NoPlan(Status expected, (Status Status, Plan? Plan) result)
        {
            Assert.AreEqual(expected, result.Status);
            Assert.IsFalse(result.Plan.HasValue);
        }

        [Test]
        public void ExactHeightAndMassAllowFullLayers()
        {
            var result = Choose(Ready | CargoFit.Feature.Refrigeration, Box, 24, new[] { Deck("p") });
            Assert.AreEqual(Status.Planned, result.Status);
            var plan = result.Plan.Value;
            Assert.IsFalse(plan.Rotated);
            Assert.AreEqual(6L, plan.PerLayer);
            Assert.AreEqual(2, plan.HeightLimitLayers);
            Assert.AreEqual(12L, plan.Capacity);
            Assert.AreEqual(2L, plan.PalletCount);
            Assert.AreEqual(0L, plan.EmptySlots);
        }

        [Test]
        public void RotationAvoidsOverhang()
        {
            var p = new Pallet("r", 400, 1200, 100, 150, 5000);
            var plan = Choose(Ready, Box, 9, new[] { p }).Plan.Value;
            Assert.IsTrue(plan.Rotated);
            Assert.AreEqual(4L, plan.Capacity);
            Assert.AreEqual(3L, plan.PalletCount);
            Assert.AreEqual(3L, plan.EmptySlots);
        }

        [Test]
        public void BetterGridWinsEvenWhenBothFit()
        {
            var p = new Pallet("r", 1000, 1200, 100, 150, 20000);
            Assert.AreEqual(10L, Choose(Ready, Box, 10, new[] { p }).Plan.Value.PerLayer);
            var reversed = new Pallet("n", 1200, 1000, 100, 150, 20000);
            Assert.IsFalse(Choose(Ready, Box, 10, new[] { reversed }).Plan.Value.Rotated);
        }

        [Test]
        public void OneMillimetreOrGramBelowLimit()
        {
            Assert.AreEqual(6L, Choose(Ready, Box, 12, new[] { Deck("h", 12000, 199) }).Plan.Value.Capacity);
            Assert.AreEqual(11L, Choose(Ready, Box, 12, new[] { Deck("m", 11999) }).Plan.Value.Capacity);
        }

        [Test]
        public void CountThenWasteThenOrdinalWithoutMutation()
        {
            var options = new[] { Deck("a", 6000), Deck("Z", 6000), Deck("b", 5000), Deck("c", 4000) };
            var first = Choose(Ready, Box, 12, options).Plan.Value;
            Assert.AreEqual("Z", first.PalletId);
            Assert.AreEqual("a", options[0].Id);
            Assert.AreEqual(first, Choose(Ready, Box, 12, options).Plan.Value);
            Assert.AreEqual(first, Choose(Ready, Box, 12, new[] { options[1], options[0] }).Plan.Value);
            Assert.AreEqual("b", Choose(Ready, Box, 10, options).Plan.Value.PalletId);
            Assert.AreEqual("Z", Choose(Ready, Box, 11, options).Plan.Value.PalletId);
        }

        [Test]
        public void NoUsableCapacity()
        {
            var small = new Pallet("s", 599, 599, 100, 200, 12000);
            var options = new[] { small, Deck("m", 999), Deck("h", 12000, 149), Deck("zero", 0) };
            NoPlan(Status.Infeasible, Choose(Ready, Box, 1, options));
            NoPlan(Status.Infeasible, Choose(Ready, Box, 1, new Pallet[0]));
            Assert.AreEqual("ok", Choose(Ready, Box, 1, new[] { small, Deck("ok") }).Plan.Value.PalletId);
        }

        [Test]
        public void CargoGatePrecedesValidation()
        {
            NoPlan(Status.Unknown, Choose(null, default, 0, null));
            NoPlan(Status.Unknown, Choose((CargoFit.Feature)9, Box, 1, new[] { Deck("p") }));
            NoPlan(Status.Incompatible, Choose(CargoFit.Feature.None, default, 0, null));
            NoPlan(Status.Incompatible, Choose(CargoFit.Feature.LooseBulk, Box, 1, new[] { Deck("p") }));
        }

        [Test]
        public void RejectsBadDefinitionsEvenAfterValidCandidate()
        {
            foreach (var bad in new[] { Deck(null), Deck(" "), Deck("p"), Deck("q", -1),
                Deck("q", 1, 0), new Pallet("q", 1, 1, -1, 1, 1), new Pallet("q", 0, 1, 1, 2, 1) })
                NoPlan(Status.InvalidData, Choose(Ready, Box, 1, new[] { Deck("p"), bad }));
            NoPlan(Status.InvalidData, Choose(Ready, Box, 1, null));
            NoPlan(Status.InvalidData, Choose(Ready, Box, 0, new[] { Deck("p") }));
            NoPlan(Status.InvalidData, Choose(Ready, new Package(1, 1, 0, 1), 1, new[] { Deck("p") }));
            NoPlan(Status.InvalidData, Choose(Ready, new Package(1, 1, 1, -1), 1, new[] { Deck("p") }));
        }

        [Test]
        public void ExtremeProductsAndRoundingDoNotWrap()
        {
            const int n = int.MaxValue;
            var huge = new Pallet("big", n, n, 1, n, long.MaxValue);
            var plan = Choose(Ready, new Package(1, 1, 1, 1), long.MaxValue, new[] { huge }).Plan.Value;
            Assert.AreEqual(long.MaxValue, plan.Capacity);
            Assert.AreEqual(1L, plan.PalletCount);
            var pair = Choose(Ready, Box, long.MaxValue, new[] { Deck("two", 2000) }).Plan.Value;
            Assert.AreEqual(long.MaxValue / 2 + 1, pair.PalletCount);
            Assert.AreEqual(1L, pair.EmptySlots);
        }
    }
}
