using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.QuarryLoader;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: all fixture IDs, times and declarations.
    public class B2504Tests
    {
        private const CargoFit.Feature Bulk = CargoFit.Feature.LooseBulk;

        private static void Check(CargoFit.Feature? declared, long arrival, long closing,
            long duration, Loader[] loaders, Status expected, string id = null, long? start = null)
        {
            var result = Find(declared, arrival, closing, duration, loaders);
            Assert.That(result.Status, Is.EqualTo(expected));
            Assert.That(result.LoaderId, Is.EqualTo(id));
            Assert.That(result.Start, Is.EqualTo(start));
        }

        [Test]
        public void CargoDeclarationGatesScheduling()
        {
            var loaders = new[] { new Loader("L", new Busy[0]) };
            Check(null, 10, 20, 10, loaders, Status.Unknown);
            Check(CargoFit.Feature.None, 10, 20, 10, loaders, Status.Incompatible);
            Check(Bulk, 10, 20, 10, loaders, Status.Found, "L", 10);
        }

        [Test]
        public void MergesNestedAndTouchingPeriodsAndFinishesAtClosing()
        {
            var busy = new[] { new Busy(15, 17), new Busy(30, 35), new Busy(5, 25), new Busy(20, 30) };
            var loaders = new[] { new Loader("a", busy), new Loader("Z", busy) };
            Check(Bulk, 10, 45, 10, loaders, Status.Found, "Z", 35);
            Check(Bulk, 10, 44, 10, loaders, Status.NoWindow);
            Assert.That(busy[0].From, Is.EqualTo(15));
        }

        [Test]
        public void EarliestGapWinsEvenWithLaterOrdinalId()
        {
            var slow = new Loader("A", new[] { new Busy(9, 21) });
            var fast = new Loader("B", new[] { new Busy(20, 40), new Busy(0, 10) });
            Check(Bulk, 10, 40, 10, new[] { slow, fast }, Status.Found, "B", 10);
        }

        [Test]
        public void RejectsMalformedDataEvenAfterFindingASlot()
        {
            var ok = new Loader("L", new Busy[0]);
            var bad = new Loader("X", new[] { new Busy(20, 19) });
            Check(Bulk, 0, 20, 1, new[] { ok, bad }, Status.InvalidInput);
            Check(Bulk, 0, 20, 1, new[] { ok, ok }, Status.InvalidInput);
            Check(Bulk, 0, 20, 0, new[] { ok }, Status.InvalidInput);
            Check(Bulk, -1, 20, 1, new[] { ok }, Status.InvalidInput);
            Check(Bulk, 21, 20, 1, new[] { ok }, Status.InvalidInput);
            Check(Bulk, 0, 20, 1, null, Status.InvalidInput);
            Check(Bulk, 0, 20, 1, new Loader[0], Status.NoWindow);
        }

        [Test]
        public void ChecksCapacityWithoutOverflow()
        {
            var loaders = new[] { new Loader("L", new Busy[0]) };
            Check(Bulk, long.MaxValue - 1, long.MaxValue, 2, loaders, Status.NoWindow);
            Check(Bulk, long.MaxValue - 1, long.MaxValue, 1, loaders, Status.Found, "L", long.MaxValue - 1);
        }
    }
}
