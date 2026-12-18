using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.OrchardPressHopper;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic minutes and masses.
    public class B3809Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void DrawFreesSpaceBeforeExactDropAndLaterShortfall()
        {
            var input = new[]
            {
                new Event("press", 1440, Kind.Draw, 13),
                new Event("A", 1439, Kind.Drop, 6),
                new Event("press", 1439, Kind.Draw, 4)
            };
            var r = Simulate(Pallets | CargoFit.Feature.Refrigeration, 10, 8, input);
            Assert.AreEqual(Status.Completed, r.Outcome);
            Assert.AreEqual(4, r.Steps[0].StockAfterKg);
            Assert.AreEqual(10, r.Steps[1].StockAfterKg);
            Assert.AreEqual(10, r.Steps[2].AppliedKg);
            Assert.AreEqual(3L, r.UnmetDrawKg);
            Assert.AreEqual(0, r.FinalKg);
            Assert.AreEqual(10, r.FreeKg);
            Assert.AreEqual(0, r.RejectedDrops);
            Assert.AreEqual(1440, input[0].Minute);
            Assert.AreEqual(Kind.Draw, input[2].Type);
        }

        [Test]
        public void OneOverLeavesRoomForNextTruckInOrdinalOrder()
        {
            var r = Simulate(Pallets, 10, 4, new[]
            {
                new Event("a", 0, Kind.Drop, 6),
                new Event("Z", 0, Kind.Drop, 7)
            });
            Assert.AreEqual("Z", r.Steps[0].Request.Id);
            Assert.AreEqual(true, r.Steps[0].Rejected);
            Assert.AreEqual(0, r.Steps[0].AppliedKg);
            Assert.AreEqual(4, r.Steps[0].StockAfterKg);
            Assert.AreEqual(6, r.Steps[1].AppliedKg);
            Assert.AreEqual(1, r.RejectedDrops);
            Assert.AreEqual(0, r.FreeKg);
        }

        [Test]
        public void RepeatedEventsKeepInputOrderAndEveryRefusal()
        {
            var drop = new Event("A", 1, Kind.Drop, 2);
            var r = Simulate(Pallets, 3, 0, new[] { drop, drop, new Event("A", 1, Kind.Drop, 1) });
            Assert.AreEqual(3, r.Steps.Count);
            Assert.AreEqual(2, r.Steps[0].AppliedKg);
            Assert.AreEqual(true, r.Steps[1].Rejected);
            Assert.AreEqual(3, r.FinalKg);
        }

        [Test]
        public void FullHopperRejectsAllWithoutOverflow()
        {
            var r = Simulate(Pallets, int.MaxValue, int.MaxValue,
                new[] { new Event("A", int.MaxValue, Kind.Drop, int.MaxValue) });
            Assert.AreEqual(Status.Completed, r.Outcome);
            Assert.AreEqual(1, r.RejectedDrops);
            Assert.AreEqual(int.MaxValue, r.FinalKg);
            Assert.AreEqual(0L, r.UnmetDrawKg);
        }

        [Test]
        public void EmptyDrawsAccumulateBeyondInt32()
        {
            var draw = new Event("P", 0, Kind.Draw, int.MaxValue);
            var r = Simulate(Pallets, 1, 0, new[] { draw, draw });
            Assert.AreEqual(2L * int.MaxValue, r.UnmetDrawKg);
            Assert.AreEqual(0, r.Steps[0].AppliedKg);
            Assert.AreEqual(0, r.FinalKg);
        }

        [Test]
        public void EmptyScheduleKeepsInitialStock()
        {
            var r = Simulate(Pallets, 8, 3, new Event[0]);
            Assert.AreEqual(Status.Completed, r.Outcome);
            Assert.AreEqual(3, r.FinalKg);
            Assert.AreEqual(5, r.FreeKg);
        }

        [Test]
        public void CargoGatePrecedesInputValidation()
        {
            Assert.AreEqual(Status.Unknown, Simulate(null, 0, -1, null).Outcome);
            Assert.AreEqual(Status.Unknown, Simulate((CargoFit.Feature)8, 1, 0, null).Outcome);
            Assert.AreEqual(Status.Incompatible, Simulate(CargoFit.Feature.None, 0, 0, null).Outcome);
            var r = Simulate(CargoFit.Feature.LooseBulk, 1, 0, new[] { new Event("A", 0, Kind.Drop, 1) });
            Assert.AreEqual(Status.Incompatible, r.Outcome);
            Assert.AreEqual(0, r.Steps.Count);
        }

        [Test]
        public void RejectsInvalidBoundsAndMissingSchedule()
        {
            var empty = new Event[0];
            Assert.AreEqual(Status.InvalidInput, Simulate(Pallets, 0, 0, empty).Outcome);
            Assert.AreEqual(Status.InvalidInput, Simulate(Pallets, 1, -1, empty).Outcome);
            Assert.AreEqual(Status.InvalidInput, Simulate(Pallets, 1, 2, empty).Outcome);
            Assert.AreEqual(Status.InvalidInput, Simulate(Pallets, 1, 0, null).Outcome);
        }

        [Test]
        public void InvalidEventDiscardsEntireSchedule()
        {
            foreach (var bad in new[]
            {
                new Event(null, 0, Kind.Draw, 1),
                new Event("", 0, Kind.Draw, 1),
                new Event(" ", 0, Kind.Drop, 1),
                new Event("A", -1, Kind.Drop, 1),
                new Event("A", 0, Kind.Drop, 0),
                new Event("A", 0, Kind.Draw, -1),
                new Event("A", 0, (Kind)2, 1)
            })
            {
                var r = Simulate(Pallets, 1, 0, new[] { new Event("B", 0, Kind.Drop, 1), bad });
                Assert.AreEqual(Status.InvalidInput, r.Outcome);
                Assert.AreEqual(0, r.Steps.Count);
            }
        }
    }
}
