using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.RailBooking;
using F = Game.Gameplay.CargoFit.Feature;
using V = Game.Gameplay.CargoFit.Verdict;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: fictional departure, simulation minutes from a common epoch.
    public class B2404Tests
    {
        private static readonly Entry[] History =
        {
            new Entry("A", 2, State.Confirmed, 60, 90, 2),
            new Entry("A", 1, State.Hold, 30, 80, 1),
            new Entry("B", 1, State.Hold, 40, 60, 1),
            new Entry("a", 2, State.Hold, 50, 70, 1)
        };

        [Test]
        public void LatestVersionAndHalfOpenIntervals()
        {
            Expect(F.Pallets, V.Compatible, 5, 60, History, Outcome.Available, 2);
            Expect(F.Pallets, V.Compatible, 5, 70, History, Outcome.Available, 3);
            Expect(F.Pallets, V.Compatible, 3, 60, History, Outcome.Full, 0);
            Expect(F.Pallets, V.Compatible, 5, 60, new[] {
                History[1], new Entry("A", 3, State.Hold, 40, 60, 1)
            }, Outcome.Available, 5);
        }

        [Test]
        public void DeclarationGatesCounting()
        {
            Expect(null, V.Unknown, 5, 60, History, Outcome.Unknown, null);
            Expect(F.None, V.Incompatible, 5, 60, History, Outcome.Incompatible, null);
        }

        [Test]
        public void RejectsInvalidSnapshots()
        {
            Expect(F.Pallets, V.Compatible, 2, 60, History, Outcome.InvalidInput, null);
            Expect(F.Pallets, V.Compatible, 5, 60, null, Outcome.InvalidInput, null);
            Expect(F.Pallets, V.Compatible, 5, 60, new[] {
                History[0], History[1], History[1]
            }, Outcome.InvalidInput, null);
            Expect(F.Pallets, V.Compatible, 5, 60, new[] {
                new Entry("X", 1, State.Hold, 60, 60, 1)
            }, Outcome.InvalidInput, null);
            Expect(F.Pallets, V.Compatible, int.MaxValue, 60, new[] {
                History[0], new Entry("X", long.MaxValue, State.Hold, 0, long.MaxValue, int.MaxValue)
            }, Outcome.InvalidInput, null);
        }

        private static void Expect(F? declared, V verdict, int capacity, long now,
            Entry[] entries, Outcome status, int? free)
        {
            var fit = CargoFit.Check(F.Pallets, declared);
            var result = RailBooking.Check(declared, capacity, now, entries);
            Assert.AreEqual(verdict, fit.Status);
            Assert.AreEqual(status, result.Status);
            Assert.AreEqual(free, result.Free);
        }
    }
}
