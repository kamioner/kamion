using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.OrchardPressGate;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic orchard schedules in simulation minutes.
    public class B3802Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        private static void Check(Result result, Status state, string id = null,
            long? wait = null, long? departure = null)
        {
            Assert.AreEqual(state, result.State);
            Assert.AreEqual(id, result.WindowId);
            Assert.AreEqual(wait, result.WaitMinutes);
            Assert.AreEqual(departure, result.DepartureMinute);
        }

        [Test]
        public void UnsortedWindowsSkipShortSlotAndPreserveInput()
        {
            var windows = new[] { new Window("late", 90, 120), new Window("short", 20, 39),
                new Window("first", 50, 60) };
            var snapshot = (Window[])windows.Clone();
            Check(Plan(Pallets | CargoFit.Feature.Refrigeration, 20, 10, 10, windows),
                Status.Scheduled, "first", 20, 60);
            CollectionAssert.AreEqual(snapshot, windows);
        }

        [Test]
        public void ArrivalDuringOpeningBreaksDepartureTieByOrdinalId()
        {
            var a = new Window("a", 0, 60);
            var z = new Window("Z", 20, 50);
            Check(Plan(Pallets, 40, 0, 10, new[] { a, z }), Status.Scheduled, "Z", 0, 50);
            Check(Plan(Pallets, 40, 0, 10, new[] { z, a }), Status.Scheduled, "Z", 0, 50);
        }

        [Test]
        public void ArrivalAtOpeningCanCrossMidnight()
        {
            Check(Plan(Pallets, 1435, 5, 10, new[] { new Window("night", 1440, 1450) }),
                Status.Scheduled, "night", 0, 1450);
        }

        [Test]
        public void OneMinuteLateOrNoWindows()
        {
            Check(Plan(Pallets, 31, 0, 10, new[] { new Window("A", 0, 40) }), Status.NoWindow);
            Check(Plan(Pallets, 0, 0, 1, new Window[0]), Status.NoWindow);
        }

        [Test]
        public void VehicleCheckPrecedesScheduleValidation()
        {
            Check(Plan(null, -1, 0, 0, null), Status.Unknown);
            Check(Plan((CargoFit.Feature)128, -1, 0, 0, null), Status.Unknown);
            Check(Plan(CargoFit.Feature.None, -1, 0, 0, null), Status.Incompatible);
            Check(Plan(Pallets, 0, 0, 1, null), Status.InvalidData);
        }

        [Test]
        public void InvalidDefinitionAfterValidChoice()
        {
            var valid = new Window("A", 0, 10);
            foreach (var bad in new[] { new Window("A", 20, 30), new Window(" ", 0, 1),
                new Window("", 0, 1), new Window(null, 0, 1), new Window("B", -1, 1),
                new Window("B", 2, 2), new Window("B", 3, 2) })
                Check(Plan(Pallets, 0, 0, 1, new[] { valid, bad }), Status.InvalidData);
        }

        [Test]
        public void InvalidDurationsAndClock()
        {
            var windows = new[] { new Window("A", 0, 10) };
            Check(Plan(Pallets, -1, 0, 1, windows), Status.InvalidData);
            Check(Plan(Pallets, 0, -1, 1, windows), Status.InvalidData);
            Check(Plan(Pallets, 0, 0, -1, windows), Status.InvalidData);
            Check(Plan(Pallets, 0, 0, 0, windows), Status.InvalidData);
        }

        [Test]
        public void MaximumMinuteAndOverflow()
        {
            const long max = long.MaxValue;
            var windows = new[] { new Window("A", max - 1, max) };
            Check(Plan(Pallets, max - 1, 0, 1, windows), Status.Scheduled, "A", 0, max);
            Check(Plan(Pallets, max, 1, 1, windows), Status.InvalidData);
            Check(Plan(Pallets, max, 0, 1, windows), Status.InvalidData);
            Check(Plan(Pallets, 0, 0, 2, windows), Status.NoWindow);
        }
    }
}
