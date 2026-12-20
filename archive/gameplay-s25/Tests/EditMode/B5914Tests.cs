using System;
using Game.Gameplay;
using NUnit.Framework;
using Rack = Game.Gameplay.GlazeRackDeposit;
using static Game.Gameplay.GlazeRackDeposit;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: all sample rates, IDs and minutes.
    public class B5914Tests
    {
        private const CargoFit.Feature Load = CargoFit.Feature.Pallets;

        private static Report Run(params Entry[] entries) =>
            Replay(Load, new[] { "a", "Z", "A" }, entries).Result;

        [Test]
        public void RefundUsesOriginalRateAndReissueStartsNewDeposit()
        {
            var events = new[]
            {
                new Entry(1439, Rack.Action.Issue, "A", "X", 1250),
                new Entry(1440, Rack.Action.Issue, "A", "Y", 1700),
                new Entry(1440, Rack.Action.Return, "A", "x", 1700),
                new Entry(1440, Rack.Action.Return, "A", "X", 1700),
                new Entry(1440, Rack.Action.Return, "A", "X", 1700),
                new Entry(1440, Rack.Action.Issue, "A", "Y", 1700),
                new Entry(1441, Rack.Action.Return, "A", "X", 1250)
            };
            var copy = (Entry[])events.Clone();
            var result = Run(events);
            var rows = result.Journal;
            Assert.AreEqual(7, rows.Count);
            Assert.AreEqual(1250, rows[0].ChangeGr);
            Assert.AreEqual(Refusal.AlreadyIssued, rows[1].Reason);
            Assert.AreEqual(Refusal.WrongRecipient, rows[2].Reason);
            Assert.AreEqual(0, rows[2].ChangeGr);
            Assert.AreEqual(-1250, rows[3].ChangeGr);
            Assert.AreEqual(Refusal.NotIssued, rows[4].Reason);
            Assert.AreEqual(1700, rows[5].ChangeGr);
            Assert.AreEqual(Refusal.WrongRecipient, rows[6].Reason);
            Assert.AreEqual(0, result.OpenGrByRecipient["X"]);
            Assert.AreEqual(1700, result.OpenGrByRecipient["Y"]);
            CollectionAssert.AreEqual(new[] { ("Y", "A", 1700L) }, result.Open);
            CollectionAssert.AreEqual(rows, Run(events).Journal);
            CollectionAssert.AreEqual(copy, events);
        }

        [Test]
        public void GroupsByOrdinalIdAndKeepsZeroRateRack()
        {
            var ids = new[] { "a", "Z", "A" };
            var result = Replay(Load | CargoFit.Feature.LooseBulk, ids, new[]
            {
                new Entry(0, Rack.Action.Issue, "a", "B", 2),
                new Entry(0, Rack.Action.Issue, "A", "b", 0),
                new Entry(long.MaxValue, Rack.Action.Issue, "Z", "B", 3)
            });
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Status);
            CollectionAssert.AreEqual(new[] { ("B", "Z", 3L), ("B", "a", 2L), ("b", "A", 0L) },
                result.Result.Open);
            Assert.AreEqual(5, result.Result.OpenGrByRecipient["B"]);
            Assert.AreEqual(0, result.Result.OpenGrByRecipient["b"]);
            CollectionAssert.AreEqual(new[] { "a", "Z", "A" }, ids);
        }

        [Test]
        public void CargoFitPrecedesValidation()
        {
            foreach (var feature in new CargoFit.Feature?[] { null, (CargoFit.Feature)9, CargoFit.Feature.None })
            {
                var result = Replay(feature, null, null);
                Assert.AreEqual(feature == CargoFit.Feature.None ? CargoFit.Verdict.Incompatible :
                    CargoFit.Verdict.Unknown, result.Status);
                Assert.IsNull(result.Result);
            }
        }

        [Test]
        public void RejectsMalformedDefinitionsAndReferences()
        {
            Assert.Throws<ArgumentNullException>(() => Replay(Load, null, null));
            Assert.Throws<ArgumentNullException>(() => Replay(Load, new string[0], null));
            Assert.Throws<ArgumentException>(() => Replay(Load, new[] { "A", "A" }, new Entry[0]));
            Assert.Throws<ArgumentException>(() => Replay(Load, new[] { " " }, new Entry[0]));
            Assert.Throws<ArgumentException>(() => Run(default(Entry)));
            Assert.Throws<ArgumentException>(() => Run(new Entry(0, Rack.Action.Issue, "A", " ", 1)));
            Assert.Throws<ArgumentException>(() => Run(new Entry(0, Rack.Action.Return, "?", "X", 1)));
        }

        [Test]
        public void RejectsInvalidRangesAndTimeReversal()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => Run(new Entry(-1, Rack.Action.Issue, "A", "X", 1)));
            Assert.Throws<ArgumentOutOfRangeException>(() => Run(new Entry(0, Rack.Action.Return, "A", "X", -1)));
            Assert.Throws<ArgumentOutOfRangeException>(() => Run(new Entry(0, (Rack.Action)2, "A", "X", 1)));
            Assert.Throws<ArgumentOutOfRangeException>(() => Run(new Entry(2, Rack.Action.Issue, "A", "X", 1),
                new Entry(1, Rack.Action.Return, "A", "X", 1)));
        }

        [Test]
        public void ChecksIntermediateOverflowAndAllowsFullRefund()
        {
            var first = new Entry(0, Rack.Action.Issue, "A", "X", long.MaxValue);
            var close = new Entry(1, Rack.Action.Return, "A", "X", 0);
            Assert.Throws<OverflowException>(() => Run(first, new Entry(1, Rack.Action.Issue, "Z", "X", 1), close));
            var result = Run(first, close);
            Assert.AreEqual(-long.MaxValue, result.Journal[1].ChangeGr);
            Assert.IsEmpty(result.Open);
            Assert.AreEqual(0, result.OpenGrByRecipient["X"]);
            Assert.IsEmpty(Run().Journal);
        }
    }
}
