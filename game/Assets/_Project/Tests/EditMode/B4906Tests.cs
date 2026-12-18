using Game.Gameplay;
using NUnit.Framework;
using P = Game.Gameplay.ParquetSequence;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic rows and hall IDs.
    public class B4906Tests
    {
        const CargoFit.Feature Equipped = CargoFit.Feature.Pallets;

        static void NoPlan(P.Result result, P.Status expected)
        {
            Assert.That(result.Status, Is.EqualTo(expected));
            Assert.That(result.Stops, Is.Empty);
            Assert.That(result.TotalMoves, Is.Zero);
        }

        [Test]
        public void SharedBlockerReturnsForNextHall()
        {
            var row = new[]
            {
                new P.Pallet("z", "C"), new P.Pallet("2", "Z"),
                new P.Pallet("a", "C"), new P.Pallet("1", "Z"),
                new P.Pallet("b", "B"), new P.Pallet("tail", "C")
            };
            var result = P.Plan(Equipped, row, new[] { "Z", "B", "C" });
            Assert.That(result.Status, Is.EqualTo(P.Status.Ready));
            Assert.That(result.TotalMoves, Is.EqualTo(4L));
            Assert.That(result.Stops.Count, Is.EqualTo(3));
            var first = result.Stops[0];
            Assert.That(first.HallId, Is.EqualTo("Z"));
            Assert.That(first.DeliveredIds, Is.EqualTo(new[] { "2", "1" }));
            Assert.That(first.MovedIds, Is.EqualTo(new[] { "z", "a" }));
            Assert.That(first.MoveCount, Is.EqualTo(2));
            Assert.That(result.Stops[1].HallId, Is.EqualTo("B"));
            Assert.That(result.Stops[1].MovedIds, Is.EqualTo(new[] { "z", "a" }));
            Assert.That(result.Stops[1].DeliveredIds, Is.EqualTo(new[] { "b" }));
            Assert.That(result.Stops[2].MovedIds, Is.Empty);
            Assert.That(result.Stops[2].DeliveredIds, Is.EqualTo(new[] { "z", "a", "tail" }));
        }

        [Test]
        public void DoorAndLastPositionAreInclusiveAndIdsAreOrdinal()
        {
            var row = new[] { new P.Pallet("x", "A"), new P.Pallet("X", "a") };
            var result = P.Plan(Equipped | CargoFit.Feature.Refrigeration, row, new[] { "A", "a" });
            Assert.That(result.Status, Is.EqualTo(P.Status.Ready));
            Assert.That(result.TotalMoves, Is.Zero);
            Assert.That(result.Stops[0].DeliveredIds, Is.EqualTo(new[] { "x" }));
            Assert.That(result.Stops[1].DeliveredIds, Is.EqualTo(new[] { "X" }));
        }

        [Test]
        public void RepeatDoesNotMutateInputs()
        {
            var row = new[] { new P.Pallet("1", "A"), new P.Pallet("2", "B") };
            var original = (P.Pallet[])row.Clone();
            var halls = new[] { "B", "A" };
            for (int i = 0; i < 2; i++)
            {
                var result = P.Plan(Equipped, row, halls);
                Assert.That(result.TotalMoves, Is.EqualTo(1L));
                Assert.That(result.Stops[0].MovedIds, Is.EqualTo(new[] { "1" }));
                Assert.That(result.Stops[1].DeliveredIds, Is.EqualTo(new[] { "1" }));
                Assert.That(row, Is.EqualTo(original));
                Assert.That(halls, Is.EqualTo(new[] { "B", "A" }));
            }
        }

        [Test]
        public void CargoFitPrecedesValidation()
        {
            NoPlan(P.Plan(null, null, null), P.Status.Unknown);
            NoPlan(P.Plan((CargoFit.Feature)8, null, null), P.Status.Unknown);
            NoPlan(P.Plan(CargoFit.Feature.None, null, null), P.Status.Incompatible);
            NoPlan(P.Plan(CargoFit.Feature.LooseBulk, null, null), P.Status.Incompatible);
        }

        [Test]
        public void MissingDeliveryPreventsPartialPlan()
        {
            NoPlan(P.Plan(Equipped, new P.Pallet[0], new[] { "A" }), P.Status.Infeasible);
            NoPlan(P.Plan(Equipped, new[] { new P.Pallet("1", "A") }, new[] { "A", "B" }),
                P.Status.Infeasible);
        }

        [Test]
        public void InvalidRoute()
        {
            var row = new[] { new P.Pallet("1", "A") };
            NoPlan(P.Plan(Equipped, null, new[] { "A" }), P.Status.InvalidData);
            NoPlan(P.Plan(Equipped, row, null), P.Status.InvalidData);
            NoPlan(P.Plan(Equipped, row, new string[0]), P.Status.InvalidData);
            NoPlan(P.Plan(Equipped, row, new[] { "A", "A" }), P.Status.InvalidData);
            NoPlan(P.Plan(Equipped, row, new[] { "A", null }), P.Status.InvalidData);
            NoPlan(P.Plan(Equipped, row, new[] { " " }), P.Status.InvalidData);
        }

        [Test]
        public void InvalidManifestTakesPriorityOverShortage()
        {
            var halls = new[] { "A", "B" };
            foreach (var bad in new[] { default(P.Pallet), new P.Pallet(" ", "A"),
                new P.Pallet("2", null), new P.Pallet("2", " "), new P.Pallet("2", "C"),
                new P.Pallet("1", "B") })
                NoPlan(P.Plan(Equipped, new[] { new P.Pallet("1", "A"), bad }, halls),
                    P.Status.InvalidData);
        }
    }
}
