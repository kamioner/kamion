using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.LibraryReadingSlot;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic simulation minutes.
    public class B3309Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void EarliestUnionPreservesInput()
        {
            var windows = new[] { new Window("z", 40, 60), new Window("b", 15, 30),
                new Window("a", 10, 20), new Window("c", 16, 17) };
            var original = (Window[])windows.Clone();
            var result = Find(Pallets, 12, 18, 55, windows);
            Assert.AreEqual(Status.Found, result.Outcome);
            Assert.AreEqual(12L, result.Start);
            Assert.AreEqual(25L, result.SpareMinutes);
            Assert.AreEqual(original, windows);
        }

        [Test]
        public void TouchingWindowsFinishExactlyAtMeeting()
        {
            var result = Find(Pallets, 0, 20, 25,
                new[] { new Window("b", 15, 30), new Window("a", 5, 15) });
            Assert.AreEqual(Status.Found, result.Outcome);
            Assert.AreEqual(5L, result.Start);
            Assert.AreEqual(0L, result.SpareMinutes);
        }

        [Test]
        public void GapRestartsUnloading()
        {
            var windows = new[] { new Window("a", 0, 5), new Window("b", 6, 20) };
            Assert.AreEqual(6L, Find(Pallets, 0, 10, 16, windows).Start);
            var result = Find(Pallets, 0, 10, 15, windows);
            Assert.AreEqual(Status.NoSlot, result.Outcome);
            Assert.IsNull(result.Start);
            Assert.IsNull(result.SpareMinutes);
            Assert.AreEqual(Status.NoSlot, Find(Pallets, 0, 1, 15, new Window[0]).Outcome);
        }

        [Test]
        public void CargoPrecedesValidation()
        {
            Assert.AreEqual(Status.Unknown, Find(null, -1, 0, -1, null).Outcome);
            Assert.AreEqual(Status.Incompatible, Find(CargoFit.Feature.None, -1, 0, -1, null).Outcome);
            Assert.AreEqual(Status.InvalidInput, Find(Pallets, 0, 1, 1, null).Outcome);
        }

        [Test]
        public void ValidateEvenAfterFeasibleWindow()
        {
            var valid = new Window("a", 0, 5);
            var windows = new[] { valid };
            Assert.AreEqual(Status.InvalidInput, Find(Pallets, -1, 1, 5, windows).Outcome);
            Assert.AreEqual(Status.InvalidInput, Find(Pallets, 0, 0, 5, windows).Outcome);
            Assert.AreEqual(Status.InvalidInput, Find(Pallets, 0, -1, 5, windows).Outcome);
            Assert.AreEqual(Status.InvalidInput, Find(Pallets, 0, 1, -1, windows).Outcome);
            Assert.AreEqual(Status.InvalidInput, Find(Pallets, 0, 1, 5, new[] { valid, new Window(" ", 6, 7) }).Outcome);
            Assert.AreEqual(Status.InvalidInput, Find(Pallets, 0, 1, 5, new[] { new Window("a", -1, 5) }).Outcome);
            Assert.AreEqual(Status.InvalidInput, Find(Pallets, 0, 1, 5, new[] { new Window("a", 2, 2) }).Outcome);
        }

        [Test]
        public void MaximumMinuteDoesNotWrap()
        {
            const long max = long.MaxValue;
            var windows = new[] { new Window("a", 0, max) };
            Assert.AreEqual(Status.NoSlot, Find(Pallets, max - 1, 2, max, windows).Outcome);
            Assert.AreEqual(0L, Find(Pallets, max - 1, 1, max, windows).SpareMinutes);
        }
    }
}
