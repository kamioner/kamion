using System;
using System.Linq;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.BookRelayMidnight;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic branch IDs, crates and simulation minutes.
    public class B7415Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        private static Entry Send(string id, long minute, string branch = "A") =>
            new Entry(id, branch, minute, Kind.Dispatch);

        private static Entry Receive(string id, long minute) =>
            new Entry(id, "A", minute, Kind.Receipt);

        [Test]
        public void GroupsByOrdinalDestinationAndPreservesDispatchSequence()
        {
            var log = new[] { Send("b", 1, "a"), Send("z", 2), Send("a", 2), Send("x", 3, "Z") };
            var original = log.ToArray();
            var first = Report(Pallets | CargoFit.Feature.Refrigeration, 1440, log);
            Assert.AreEqual(CargoFit.Verdict.Compatible, first.Status);
            CollectionAssert.AreEqual(new[] { "z", "a", "x", "b" }, first.InTransit.Select(e => e.CrateId));
            CollectionAssert.AreEqual(first.InTransit, Report(Pallets, 1440, log).InTransit);
            CollectionAssert.AreEqual(original, log);
        }

        [Test]
        public void ReceiptBeforeMidnightClosesTransfer()
        {
            Assert.IsEmpty(Report(Pallets, 1440, new[] { Send("x", 0), Receive("x", 1439) }).InTransit);
        }

        [Test]
        public void ReceiptAtMidnightCountsOnlyNextDay()
        {
            var log = new[] { Send("x", 1439), Receive("x", 1440) };
            Assert.AreEqual("x", Report(Pallets, 1440, log).InTransit.Single().CrateId);
            Assert.IsEmpty(Report(Pallets, 2880, log).InTransit);
        }

        [Test]
        public void DispatchAtMidnightAndMissingReceipt()
        {
            var log = new[] { Send("x", 1440) };
            Assert.IsEmpty(Report(Pallets, 1440, log).InTransit);
            Assert.AreEqual("x", Report(Pallets, 2880, log).InTransit.Single().CrateId);
        }

        [Test]
        public void ExtremeMinutesDoNotWrap()
        {
            long boundary = long.MaxValue - long.MaxValue % 1440;
            var log = new[] { Send("x", 0), Receive("x", long.MaxValue) };
            Assert.IsEmpty(Report(Pallets, 0, log).InTransit);
            Assert.AreEqual(1, Report(Pallets, boundary, log).InTransit.Count);
        }

        [Test]
        public void FitGatesOperation()
        {
            foreach (CargoFit.Feature? feature in new CargoFit.Feature?[] { null, (CargoFit.Feature)8 })
            {
                var unknown = Report(feature, 1440, new[] { Send("x", 1) });
                Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Status);
                Assert.IsNull(unknown.InTransit);
            }
            var incompatible = Report(CargoFit.Feature.None, 1440, Array.Empty<Entry>());
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatible.Status);
            Assert.IsNull(incompatible.InTransit);
        }

        [Test]
        public void RejectsBadRangesAndIds()
        {
            Assert.Throws<ArgumentNullException>(() => Report(Pallets, 1440, null));
            Assert.Throws<ArgumentOutOfRangeException>(() => Report(Pallets, -1440, Array.Empty<Entry>()));
            Assert.Throws<ArgumentOutOfRangeException>(() => Report(Pallets, 1441, Array.Empty<Entry>()));
            Assert.Throws<ArgumentOutOfRangeException>(() => Report(Pallets, 1440, new[] { Send("x", -1) }));
            Assert.Throws<ArgumentOutOfRangeException>(() => Report(Pallets, 1440, new[] { new Entry("x", "A", 0, (Kind)2) }));
            Assert.Throws<ArgumentException>(() => Report(Pallets, 1440, new[] { Send(null, 0) }));
            Assert.Throws<ArgumentException>(() => Report(Pallets, 1440, new[] { Send("x", 0, " ") }));
        }

        [Test]
        public void RejectsDuplicateUnmatchedAndReversedEvents()
        {
            var sent = Send("x", 1);
            var received = Receive("x", 1);
            Assert.IsEmpty(Report(Pallets, 1440, new[] { sent, received }).InTransit);
            Assert.Throws<ArgumentException>(() => Report(Pallets, 1440, new[] { received, sent }));
            Assert.Throws<ArgumentException>(() => Report(Pallets, 1440, new[] { sent, sent }));
            Assert.Throws<ArgumentException>(() => Report(Pallets, 1440, new[] { sent, received, Receive("x", 1441) }));
            Assert.Throws<ArgumentException>(() => Report(Pallets, 1440, new[] { Send("x", 1, "B"), received }));
            Assert.Throws<ArgumentOutOfRangeException>(() => Report(Pallets, 1440, new[] { sent, Send("y", 0) }));
        }
    }
}
