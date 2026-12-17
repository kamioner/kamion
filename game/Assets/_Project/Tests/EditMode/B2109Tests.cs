using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.DockTransferBay;
using Feature = Game.Gameplay.CargoFit.Feature;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: all times, identifiers and declarations below.
    public class B2109Tests
    {
        private static Bay Open(string id) => new Bay(id, new[] { new Interval(0, 30) },
            System.Array.Empty<Interval>());

        private static void Check(Result result, Status expected, string id = null,
            long? start = null, long? end = null)
        {
            Assert.AreEqual(expected, result.State);
            Assert.AreEqual(id, result.BayId);
            Assert.AreEqual(start, result.Slot?.Start);
            Assert.AreEqual(end, result.Slot?.End);
        }

        [Test]
        public void DeclarationGatesSearch()
        {
            Check(Find(null, 5, 10, null), Status.Unknown);
            Check(Find(Feature.None, 5, 10, null), Status.Incompatible);
            Check(Find(Feature.Pallets, 5, 10, new[] { Open("A") }), Status.Available, "A", 5, 15);
        }

        [Test]
        public void NestedAndOverlappingLeaveExactGap()
        {
            var busy = new[] { new Interval(25, 30), new Interval(4, 6),
                new Interval(0, 12), new Interval(10, 15) };
            var bays = new[] { new Bay("B", Open("B").Windows, busy) };
            Check(Find(Feature.Pallets, 2, 10, bays), Status.Available, "B", 15, 25);
            Check(Find(Feature.Pallets, 2, 11, bays), Status.NoSlot);
            Assert.AreEqual(25L, busy[0].Start);
        }

        [Test]
        public void ContinuousWindowsAndOrdinalTie()
        {
            var windows = new[] { new Interval(20, 30), new Interval(0, 5), new Interval(15, 20) };
            var bay = new Bay("A", windows, new[] { new Interval(2, 16) });
            Check(Find(Feature.Pallets, 0, 12, new[] { bay }), Status.Available, "A", 16, 28);
            Check(Find(Feature.Pallets, 0, 12, new[] { bay, Open("a"), Open("Z") }),
                Status.Available, "Z", 0, 12);
            Check(Find(Feature.Pallets, 0, 12, new[] { Open("Z"), Open("a"), bay }),
                Status.Available, "Z", 0, 12);
            Assert.AreEqual(20L, windows[0].Start);
        }

        [Test]
        public void InvalidAndExtremeInputs()
        {
            var p = Feature.Pallets;
            Check(Find(p, 0, 1, null), Status.InvalidInput);
            Check(Find(p, -1, 1, new[] { Open("A") }), Status.InvalidInput);
            Check(Find(p, 0, 0, new[] { Open("A") }), Status.InvalidInput);
            Check(Find(p, 0, 1, new[] { Open("A"), Open("A") }), Status.InvalidInput);
            Check(Find(p, 0, 1, new[] { new Bay("B", Open("B").Windows,
                new[] { new Interval(2, 2) }) }), Status.InvalidInput);
            const long max = long.MaxValue;
            var bays = new[] { new Bay("X", new[] { new Interval(0, max) }, Open("X").Reservations) };
            Check(Find(p, max - 1, 2, bays), Status.NoSlot);
            Check(Find(p, max - 1, 1, bays), Status.Available, "X", max - 1, max);
        }
    }
}
