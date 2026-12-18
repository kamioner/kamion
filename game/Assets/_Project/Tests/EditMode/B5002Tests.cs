using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.RinkBoards;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic dimensions in mm.
    public class B5002Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void TouchingGatesAndOrdinalSidesAreRepeatable()
        {
            var gates = new[] { new Gate("b", 9, 3), new Gate("a", 8, 1) };
            var sides = new[] { new Side("a", 12), new Side("Z", 22, gates) };
            for (int i = 0; i < 2; i++)
            {
                var result = Plan(Pallets | CargoFit.Feature.Refrigeration, 6, 4, sides);
                Assert.AreEqual(Status.Planned, result.Status);
                Assert.AreEqual(3, result.Segments.Count);
                Assert.AreEqual(6L, result.TotalCount);
                var first = result.Segments[0];
                Assert.AreEqual("Z", first.SideId);
                Assert.AreEqual(0, first.StartMm);
                Assert.AreEqual(8, first.EndMm);
                Assert.AreEqual(2, first.ShortCount);
                Assert.AreEqual(0, first.LongCount);
                var second = result.Segments[1];
                Assert.AreEqual(12, second.StartMm);
                Assert.AreEqual(22, second.EndMm);
                Assert.AreEqual(1, second.ShortCount);
                Assert.AreEqual(1, second.LongCount);
                Assert.AreEqual("a", result.Segments[2].SideId);
                Assert.AreEqual(2, result.Segments[2].LongCount);
                Assert.AreEqual("a", sides[0].Id);
                Assert.AreEqual("b", gates[0].Id);
            }
        }

        [Test]
        public void FullOpeningLeavesNoSegments()
        {
            var result = Plan(Pallets, 4, 6, new Side("s", 7, new Gate("g", 0, 7)));
            Assert.AreEqual(Status.Planned, result.Status);
            Assert.AreEqual(0, result.Segments.Count);
            Assert.AreEqual(0L, result.TotalCount);
        }

        static void NoPlan(Status expected, Result result)
        {
            Assert.AreEqual(expected, result.Status);
            Assert.AreEqual(0, result.Segments.Count);
            Assert.AreEqual(0L, result.TotalCount);
        }

        [Test]
        public void CargoPrecedesValidation()
        {
            NoPlan(Status.Unknown, Plan(null, 0, 0, null));
            NoPlan(Status.Unknown, Plan((CargoFit.Feature)9, 4, 6, new Side("s", 6)));
            NoPlan(Status.Incompatible, Plan(CargoFit.Feature.None, 0, 0, null));
            NoPlan(Status.Incompatible, Plan(CargoFit.Feature.LooseBulk, 4, 6, new Side("s", 6)));
        }

        [Test]
        public void NeverPoolRemaindersOrReturnPartialPlan()
        {
            NoPlan(Status.Impossible, Plan(Pallets, 4, 6, new Side("s", 6, new Gate("g", 2, 2))));
            NoPlan(Status.Impossible, Plan(Pallets, 4, 6, new Side("a", 6), new Side("b", 5)));
            NoPlan(Status.Impossible, Plan(Pallets, 5, 7, new Side("s", 8)));
        }

        [Test]
        public void RejectBadDefinitionsEvenAfterImpossibleGap()
        {
            NoPlan(Status.InvalidData, Plan(Pallets, 4, 6, null));
            NoPlan(Status.InvalidData, Plan(Pallets, 4, 6));
            NoPlan(Status.InvalidData, Plan(Pallets, 4, 4, new Side("s", 8)));
            NoPlan(Status.InvalidData, Plan(Pallets, 0, 4, new Side("s", 8)));
            NoPlan(Status.InvalidData, Plan(Pallets, 4, -1, new Side("s", 8)));
            NoPlan(Status.InvalidData, Plan(Pallets, 4, 6, new Side("a", 1), new Side("a", 6)));
            NoPlan(Status.InvalidData, Plan(Pallets, 4, 6, new Side("a", 4, new Gate("x", 0, 4)),
                new Side("b", 4, new Gate("x", 0, 4))));
            foreach (var side in new[]
            {
                new Side(null, 6), new Side(" ", 6), new Side("s", 0), new Side("s", 6, null),
                new Side("s", 6, new Gate("", 0, 2)), new Side("s", 6, new Gate("g", -1, 2)),
                new Side("s", 6, new Gate("g", 1, 0)), new Side("s", 6, new Gate("g", 5, 2)),
                new Side("s", 6, new Gate("a", 1, 3), new Gate("b", 3, 2)),
                new Side("s", int.MaxValue, new Gate("g", int.MaxValue - 1, 2))
            })
                NoPlan(Status.InvalidData, Plan(Pallets, 4, 6, side));
        }

        [Test]
        public void WideArithmeticAtIntLimit()
        {
            const int max = int.MaxValue;
            var result = Plan(Pallets, 1, max, new Side("a", max - 1), new Side("b", max - 1));
            Assert.AreEqual(Status.Planned, result.Status);
            Assert.AreEqual(2L * (max - 1), result.TotalCount);
            NoPlan(Status.Impossible, Plan(Pallets, max - 2, max, new Side("s", max - 1)));
        }
    }
}
