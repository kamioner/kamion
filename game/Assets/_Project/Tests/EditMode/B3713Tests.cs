using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.LinenClientStock;

namespace Game.Tests.EditMode
{
    public sealed class B3713Tests
    {
        // WORKING_VALUE: synthetic site IDs, kinds and piece counts.
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        static readonly Stock[] Empty = Array.Empty<Stock>();
        static Entry Receive(int n) => new Entry(Movement.Receipt, new Stock("A", "k", n));
        static Entry Return(int n) => new Entry(Movement.Return, new Stock("A", "k", n));

        [Test]
        public void RepeatedEntriesAndExactReturnPreserveInput()
        {
            var opening = new[] { new Stock("A", "k", 2) };
            var journal = new[] { Receive(3), Receive(3), Return(4), Return(4) };
            var r = Replay(Pallets | CargoFit.Feature.LooseBulk, opening, journal);
            Assert.AreEqual(CargoFit.Verdict.Compatible, r.Fit);
            Assert.AreEqual(Outcome.Complete, r.Status);
            Assert.AreEqual(0, r.Balances[0].Pieces);
            Assert.AreEqual(null, r.ExcessIndex);
            Assert.AreEqual(null, r.Shortage);
            Assert.AreEqual(2, opening[0].Pieces);
            Assert.AreEqual(Receive(3), journal[0]);
            Assert.AreEqual(Return(4), journal[3]);
        }

        [Test]
        public void StopsBeforeFirstExcessDespiteOtherStocksAndLaterReceipt()
        {
            var opening = new[] { new Stock("B", "k", 9), new Stock("A", "x", 8),
                new Stock("A", "k", 3) };
            var r = Replay(Pallets, opening, new[] { Return(2), Return(4), Receive(7), Return(9) });
            Assert.AreEqual(Outcome.ExcessReturn, r.Status);
            Assert.AreEqual(1, r.ExcessIndex);
            Assert.AreEqual(new Stock("A", "k", 3), r.Shortage);
            Assert.AreEqual(new Stock("A", "k", 1), r.Balances[0]);
            Assert.AreEqual(new Stock("A", "x", 8), r.Balances[1]);
            Assert.AreEqual(new Stock("B", "k", 9), r.Balances[2]);
            Assert.AreEqual("B", opening[0].SiteId);
        }

        [Test]
        public void SparseOpeningAndOrdinalOrder()
        {
            var opening = new[] { new Stock("a", "k", 0), new Stock("Z", "a", 1),
                new Stock("Z", "Z", 2) };
            var r = Replay(Pallets, opening, new[] { Receive(5) });
            Assert.AreEqual(Outcome.Complete, r.Status);
            Assert.AreEqual(4, r.Balances.Count);
            Assert.AreEqual(new Stock("A", "k", 5), r.Balances[0]);
            Assert.AreEqual(opening[2], r.Balances[1]);
            Assert.AreEqual(opening[1], r.Balances[2]);
            Assert.AreEqual(opening[0], r.Balances[3]);
            var missing = Replay(Pallets, Empty, new[] { Return(1), Receive(1) });
            Assert.AreEqual(0, missing.ExcessIndex);
            Assert.AreEqual(new Stock("A", "k", 1), missing.Shortage);
        }

        [Test]
        public void CargoGatePrecedesInputValidation()
        {
            var unknown = Replay(null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Fit);
            Assert.AreEqual(Outcome.NotChecked, unknown.Status);
            Assert.AreEqual(CargoFit.Verdict.Unknown, Replay((CargoFit.Feature)8, null, null).Fit);
            var blocked = Replay(CargoFit.Feature.None, Empty, new[] { Return(1) });
            Assert.AreEqual(CargoFit.Verdict.Incompatible, blocked.Fit);
            Assert.AreEqual(Outcome.NotChecked, blocked.Status);
            Assert.AreEqual(null, blocked.Shortage);
            Assert.AreEqual(0, blocked.Balances.Count);
        }

        [Test]
        public void InvalidDefinitions()
        {
            var none = Array.Empty<Entry>();
            var row = new Stock("A", "k", 1);
            Assert.AreEqual(Outcome.Complete, Replay(Pallets, Empty, none).Status);
            Assert.AreEqual(Outcome.InvalidData, Replay(Pallets, null, none).Status);
            Assert.AreEqual(Outcome.InvalidData, Replay(Pallets, Empty, null).Status);
            Assert.AreEqual(Outcome.InvalidData, Replay(Pallets, new[] { row, row }, none).Status);
            Assert.AreEqual(Outcome.InvalidData, Replay(Pallets, new[] { new Stock(" ", "k", 1) }, none).Status);
            Assert.AreEqual(Outcome.InvalidData, Replay(Pallets, new[] { new Stock("A", null, 1) }, none).Status);
            Assert.AreEqual(Outcome.InvalidData, Replay(Pallets, new[] { new Stock("A", "k", -1) }, none).Status);
        }

        [Test]
        public void InvalidJournalEvenAfterExcess()
        {
            var bad = new Entry((Movement)99, new Stock("A", "k", 1));
            var blank = new Entry(Movement.Return, new Stock("A", "", 1));
            Assert.AreEqual(Outcome.InvalidData, Replay(Pallets, Empty, new[] { bad }).Status);
            Assert.AreEqual(Outcome.InvalidData, Replay(Pallets, Empty, new[] { blank }).Status);
            Assert.AreEqual(Outcome.InvalidData, Replay(Pallets, Empty, new[] { Return(-1) }).Status);
            Assert.AreEqual(Outcome.InvalidData, Replay(Pallets, Empty, new[] { Return(1), Receive(0) }).Status);
        }

        [Test]
        public void MaximumAndOverflow()
        {
            var max = Receive(int.MaxValue);
            var r = Replay(Pallets, Empty, new[] { max, Return(int.MaxValue) });
            Assert.AreEqual(Outcome.Complete, r.Status);
            Assert.AreEqual(0, r.Balances[0].Pieces);
            var overflow = Replay(Pallets, Empty, new[] { max, Receive(1) });
            Assert.AreEqual(Outcome.InvalidData, overflow.Status);
            Assert.AreEqual(0, overflow.Balances.Count);
        }
    }
}
