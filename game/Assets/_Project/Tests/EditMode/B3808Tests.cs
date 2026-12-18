using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.OrchardPressIntake;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic visits, types and times in simulation minutes.
    public class B3808Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        static readonly Tipper[] One = { new Tipper("A", "X", 0) };
        static readonly Arrival[] Visit = { new Arrival("V", "X", 0, 1) };

        [Test]
        public void OrdersVisitsAndReservesEarliestCompatibleTipper()
        {
            var stations = new[] { new Tipper("a", "X", 5), new Tipper("Z", "X", 5),
                new Tipper("B", "Y", 0) };
            var visits = new[] { new Arrival("C", "X", 4, 3), new Arrival("a", "X", 2, 1),
                new Arrival("Z", "X", 2, 4) };
            var result = Schedule(Pallets | CargoFit.Feature.Refrigeration, stations, visits);
            Assert.AreEqual(Status.Scheduled, result.State);
            Assert.AreEqual(3, result.Rows.Count);
            var first = result.Rows[0];
            Assert.AreEqual("Z", first.Visit.VehicleId);
            Assert.AreEqual("Z", first.TipperId);
            Assert.AreEqual(5, first.StartMinute);
            Assert.AreEqual(9, first.EndMinute);
            Assert.AreEqual("a", result.Rows[1].TipperId);
            Assert.AreEqual(5, result.Rows[1].StartMinute);
            Assert.AreEqual("a", result.Rows[2].TipperId);
            Assert.AreEqual(6, result.Rows[2].StartMinute);
            Assert.AreEqual(9, result.Rows[2].EndMinute);
            Assert.AreEqual("C", visits[0].VehicleId);
            Assert.AreEqual("a", stations[0].Id);
            Assert.AreEqual(5, stations[0].FreeFromMinute);
        }

        [Test]
        public void ReleaseAtArrivalTiesWithIdleStation()
        {
            var stations = new[] { new Tipper("B", "X", 0), new Tipper("A", "X", 0) };
            var rows = Schedule(Pallets, stations, new[] {
                new Arrival("V", "X", 0, 7), new Arrival("V", "X", 7, 2) }).Rows;
            Assert.AreEqual(7, rows[0].EndMinute);
            Assert.AreEqual("A", rows[1].TipperId);
            Assert.AreEqual(7, rows[1].StartMinute);
            Assert.AreEqual(9, rows[1].EndMinute);
        }

        [Test]
        public void KeepsRepeatedEventsInInputOrder()
        {
            var rows = Schedule(Pallets, One, new[] {
                new Arrival("V", "X", 0, 3), Visit[0], Visit[0] }).Rows;
            Assert.AreEqual(3, rows.Count);
            Assert.AreEqual(3, rows[1].StartMinute);
            Assert.AreEqual(5, rows[2].EndMinute);
        }

        [Test]
        public void MissingTypeDoesNotBlockNextVisit()
        {
            var result = Schedule(Pallets, One, new[] { new Arrival("A", "x", 0, 3), Visit[0] });
            Assert.AreEqual(Status.Scheduled, result.State);
            Assert.AreEqual(false, result.Rows[0].HasMatch);
            Assert.AreEqual(null, result.Rows[0].StartMinute);
            Assert.AreEqual(null, result.Rows[0].EndMinute);
            Assert.AreEqual(true, result.Rows[1].HasMatch);
            Assert.AreEqual(0, result.Rows[1].StartMinute);
        }

        [Test]
        public void EmptyCollectionsAreValid()
        {
            Assert.AreEqual(false, Schedule(Pallets, new Tipper[0], Visit).Rows[0].HasMatch);
            Assert.AreEqual(Status.Scheduled, Schedule(Pallets, One, new Arrival[0]).State);
        }

        [Test]
        public void CargoFitPrecedesValidation()
        {
            Assert.AreEqual(Status.Unknown, Schedule(null, null, null).State);
            Assert.AreEqual(Status.Unknown, Schedule((CargoFit.Feature)8, One, Visit).State);
            Assert.AreEqual(Status.Incompatible, Schedule(CargoFit.Feature.None, null, null).State);
            Assert.AreEqual(0, Schedule(CargoFit.Feature.LooseBulk, One, Visit).Rows.Count);
            Assert.AreEqual(Status.Scheduled, Schedule(Pallets, One, Visit).State);
        }

        [Test]
        public void RejectsInvalidDefinitions()
        {
            Assert.AreEqual(Status.InvalidData, Schedule(Pallets, null, Visit).State);
            Assert.AreEqual(Status.InvalidData, Schedule(Pallets, new[] { One[0], new Tipper("A", "Y", 1) }, Visit).State);
            Assert.AreEqual(Status.InvalidData, Schedule(Pallets, new[] { new Tipper(" ", "X", 0) }, Visit).State);
            Assert.AreEqual(Status.InvalidData, Schedule(Pallets, new[] { new Tipper("A", null, 0) }, Visit).State);
            Assert.AreEqual(Status.InvalidData, Schedule(Pallets, new[] { new Tipper("A", "X", -1) }, Visit).State);
        }

        [Test]
        public void RejectsInvalidVisits()
        {
            Assert.AreEqual(Status.InvalidData, Schedule(Pallets, One, null).State);
            Assert.AreEqual(Status.InvalidData, Schedule(Pallets, One, new[] { new Arrival("", "X", 0, 1) }).State);
            Assert.AreEqual(Status.InvalidData, Schedule(Pallets, One, new[] { new Arrival("V", " ", 0, 1) }).State);
            Assert.AreEqual(Status.InvalidData, Schedule(Pallets, One, new[] { new Arrival("V", "X", -1, 1) }).State);
            Assert.AreEqual(Status.InvalidData, Schedule(Pallets, One, new[] { new Arrival("V", "Y", 0, 0) }).State);
            Assert.AreEqual(Status.InvalidData, Schedule(Pallets, One, new[] { new Arrival("V", "X", 0, -1) }).State);
        }

        [Test]
        public void AllowsLastMinuteButRejectsOverflowWithoutPartialRows()
        {
            var last = new Arrival("V", "X", int.MaxValue - 1, 1);
            Assert.AreEqual(int.MaxValue, Schedule(Pallets, One, new[] { last }).Rows[0].EndMinute);
            var result = Schedule(Pallets, One, new[] { last, last });
            Assert.AreEqual(Status.InvalidData, result.State);
            Assert.AreEqual(0, result.Rows.Count);
        }
    }
}
