using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.OrchestraLift;

namespace Game.Tests
{
    // WORKING_VALUE: synthetic masses, limits and simulation minutes.
    public class B4508Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void PreservesQueueAndUsesBothLimitsAcrossMidnight()
        {
            var queue = new[] { new Case("Z", 6), new Case("a", 5), new Case("A", 4),
                new Case("C", 1), new Case("D", 9) };
            var result = Plan(Pallets | CargoFit.Feature.Refrigeration, queue, 2, 15, 5, 1439, 3, 2);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Verdict);
            Assert.AreEqual(Outcome.Planned, result.Status);
            Assert.AreEqual(3, result.Groups.Count);
            Assert.AreEqual(1452L, result.LastDeliveryMinute);
            Assert.AreEqual("Z", queue[0].Id);
            queue[0] = default;
            Assert.AreEqual(1, result.Groups[0].Count);
            Assert.AreEqual("Z", result.Groups[0][0].Id);
            Assert.AreEqual("a", result.Groups[1][0].Id);
            Assert.AreEqual("A", result.Groups[1][1].Id);
            Assert.AreEqual("C", result.Groups[2][0].Id);
            Assert.AreEqual("D", result.Groups[2][1].Id);
        }

        [Test]
        public void ExactFitNeedsNoReturn()
        {
            var result = Plan(Pallets, new[] { new Case("X", 7), new Case("Y", 3) },
                2, 12, 2, 20, 4, long.MaxValue);
            Assert.AreEqual(1, result.Groups.Count);
            Assert.AreEqual(24L, result.LastDeliveryMinute);
        }

        [Test]
        public void EmptyQueueHasNoDelivery()
        {
            var result = Plan(Pallets, new Case[0], 1, 0, 0, 0, 1, 0);
            Assert.AreEqual(0, result.Groups.Count);
            Assert.IsNull(result.LastDeliveryMinute);
        }

        [Test]
        public void CargoCheckPrecedesValidation()
        {
            var unknown = Plan(null, null, 0, 0, 0, 0, 0, 0);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Verdict);
            NoPlan(unknown, Outcome.Blocked);
            var rejected = Plan(CargoFit.Feature.None, null, 0, 0, 0, 0, 0, 0);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, rejected.Verdict);
            NoPlan(rejected, Outcome.Blocked);
        }

        [Test]
        public void NoPayloadOrOversizedCaseLeavesNoPartialPlan()
        {
            var queue = new[] { new Case("X", 1), new Case("Y", 2) };
            foreach (long crew in new long[] { 1, 2, 3 })
                NoPlan(Plan(Pallets, queue, 2, 2, crew, 0, 1, 1), Outcome.Impossible);
        }

        [Test]
        public void RejectsBadDefinitionsEvenAfterOversizedItem()
        {
            foreach (var item in new[] { default(Case), new Case(" ", 1), new Case("X", 1), new Case("Y", 0) })
                NoPlan(Plan(Pallets, new[] { new Case("X", 2), item }, 2, 1, 0, 0, 1, 0), Outcome.InvalidData);
        }

        [Test]
        public void RejectsInvalidRanges()
        {
            var q = new[] { new Case("X", 1) };
            NoPlan(Plan(Pallets, null, 1, 1, 0, 0, 1, 0), Outcome.InvalidData);
            NoPlan(Plan(Pallets, q, 0, 1, 0, 0, 1, 0), Outcome.InvalidData);
            NoPlan(Plan(Pallets, q, 1, -1, 0, 0, 1, 0), Outcome.InvalidData);
            NoPlan(Plan(Pallets, q, 1, 1, -1, 0, 1, 0), Outcome.InvalidData);
            NoPlan(Plan(Pallets, q, 1, 1, 0, -1, 1, 0), Outcome.InvalidData);
            NoPlan(Plan(Pallets, q, 1, 1, 0, 0, 0, 0), Outcome.InvalidData);
            NoPlan(Plan(Pallets, q, 1, 1, 0, 0, 1, -1), Outcome.InvalidData);
        }

        [Test]
        public void MassAndTimeCannotWrap()
        {
            const long max = long.MaxValue;
            var q = new[] { new Case("X", max), new Case("Y", 1) };
            Assert.AreEqual(2, Plan(Pallets, q, 2, max, 0, 0, 1, 0).Groups.Count);
            NoPlan(Plan(Pallets, q, 2, max, 0, max, 1, 0), Outcome.InvalidData);
            NoPlan(Plan(Pallets, q, 2, max, 0, 0, max, 0), Outcome.InvalidData);
            NoPlan(Plan(Pallets, q, 2, max, 0, 0, 1, max), Outcome.InvalidData);
        }

        private static void NoPlan(Result result, Outcome expected)
        {
            Assert.AreEqual(expected, result.Status);
            Assert.IsNull(result.Groups);
            Assert.IsNull(result.LastDeliveryMinute);
        }
    }
}
