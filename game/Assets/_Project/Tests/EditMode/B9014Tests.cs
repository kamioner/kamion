using System;
using Game.Gameplay;
using NUnit.Framework;
using Event = Game.Gameplay.GlazingRackDeposit.Event;
using Action = Game.Gameplay.GlazingRackDeposit.Action;
using Status = Game.Gameplay.GlazingRackDeposit.Status;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: fictional Lomza rack IDs, tariffs in grosze and simulation minutes.
    public sealed class B9014Tests
    {
        private static Event[] TypicalEvents() => new[]
        {
            new Event(10, Action.Issue, "R-z", 1500),
            new Event(20, Action.Issue, "R-a", 800),
            new Event(30, Action.Return, "R-z", 1900),
            new Event(40, Action.Issue, "R-z", 1900),
            new Event(50, Action.Return, "R-a", 900),
            new Event(60, Action.Return, "R-z", 2100)
        };

        private static void AssertOpen(GlazingRackDeposit.Snapshot row, params (string Id, long DepositGr, long Minute)[] expected)
        {
            Assert.AreEqual(expected.Length, row.Open.Count);
            for (int i = 0; i < expected.Length; i++)
            {
                Assert.AreEqual(expected[i].Id, row.Open[i].RackId);
                Assert.AreEqual(expected[i].DepositGr, row.Open[i].DepositGr);
                Assert.AreEqual(expected[i].Minute, row.Open[i].IssuedMinute);
            }
        }

        private static void AssertEmpty(GlazingRackDeposit.Result result, Status status)
        {
            Assert.AreEqual(status, result.State);
            Assert.AreEqual(0, result.Journal.Count);
            Assert.AreEqual(0L, result.RefundedGr);
            Assert.AreEqual(0L, result.OpenBalanceGr);
        }

        [Test]
        public void TypicalIssuesAndReturnsKeepOriginalDepositAfterEachEvent()
        {
            var result = GlazingRackDeposit.Evaluate(TypicalEvents());
            Assert.AreEqual(Status.Settled, result.State);
            Assert.IsNull(result.FailedIndex);
            Assert.AreEqual(6, result.Journal.Count);
            Assert.AreEqual(4200L, result.RefundedGr);
            Assert.AreEqual(0L, result.OpenBalanceGr);

            Assert.AreEqual(0L, result.Journal[0].RefundGr);
            Assert.AreEqual(1500L, result.Journal[0].OpenBalanceGr);
            AssertOpen(result.Journal[0], ("R-z", 1500L, 10L));

            Assert.AreEqual(0L, result.Journal[1].RefundGr);
            Assert.AreEqual(2300L, result.Journal[1].OpenBalanceGr);
            AssertOpen(result.Journal[1],
                ("R-a", 800L, 20L),
                ("R-z", 1500L, 10L));

            Assert.AreEqual(1500L, result.Journal[2].RefundGr);
            Assert.AreEqual(800L, result.Journal[2].OpenBalanceGr);
            AssertOpen(result.Journal[2], ("R-a", 800L, 20L));

            Assert.AreEqual(0L, result.Journal[3].RefundGr);
            Assert.AreEqual(2700L, result.Journal[3].OpenBalanceGr);
            AssertOpen(result.Journal[3],
                ("R-a", 800L, 20L),
                ("R-z", 1900L, 40L));

            Assert.AreEqual(800L, result.Journal[4].RefundGr);
            Assert.AreEqual(1900L, result.Journal[4].OpenBalanceGr);
            AssertOpen(result.Journal[4], ("R-z", 1900L, 40L));

            Assert.AreEqual(1900L, result.Journal[5].RefundGr);
            Assert.AreEqual(0L, result.Journal[5].OpenBalanceGr);
            Assert.AreEqual(0, result.Journal[5].Open.Count);
        }

        [Test]
        public void TariffChangeBeforeReturnKeepsOriginalRefund()
        {
            var events = new[]
            {
                new Event(12, Action.Issue, "R-1", 1250),
                new Event(18, Action.Return, "R-1", 1700)
            };
            var result = GlazingRackDeposit.Evaluate(events);
            Assert.AreEqual(Status.Settled, result.State);
            Assert.AreEqual(2, result.Journal.Count);
            Assert.AreEqual(0L, result.Journal[0].RefundGr);
            Assert.AreEqual(1250L, result.Journal[0].OpenBalanceGr);
            Assert.AreEqual(1250L, result.Journal[1].RefundGr);
            Assert.AreEqual(0L, result.Journal[1].OpenBalanceGr);
            Assert.AreEqual(1250L, result.RefundedGr);
            Assert.AreNotEqual(1700L, result.Journal[1].RefundGr);

            var reissued = GlazingRackDeposit.Evaluate(new[]
            {
                new Event(12, Action.Issue, "R-1", 1250),
                new Event(18, Action.Return, "R-1", 1700),
                new Event(24, Action.Issue, "R-1", 1700),
                new Event(30, Action.Return, "R-1", 2100)
            });
            Assert.AreEqual(Status.Settled, reissued.State);
            Assert.AreEqual(1250L, reissued.Journal[1].RefundGr);
            Assert.AreEqual(1700L, reissued.Journal[3].RefundGr);
            Assert.AreEqual(2950L, reissued.RefundedGr);
            Assert.AreEqual(0L, reissued.OpenBalanceGr);
        }

        [Test]
        public void ImpossibleSequenceIsNoSolutionWithoutPartialJournal()
        {
            var missing = GlazingRackDeposit.Evaluate(new[]
            {
                new Event(4, Action.Return, "R-1", 1250)
            });
            AssertEmpty(missing, Status.NoSolution);
            Assert.AreEqual(0, missing.FailedIndex);

            var doubled = GlazingRackDeposit.Evaluate(new[]
            {
                new Event(4, Action.Issue, "R-1", 1250),
                new Event(5, Action.Issue, "R-1", 1700)
            });
            AssertEmpty(doubled, Status.NoSolution);
            Assert.AreEqual(1, doubled.FailedIndex);

            var twice = GlazingRackDeposit.Evaluate(new[]
            {
                new Event(4, Action.Issue, "R-1", 1250),
                new Event(5, Action.Return, "R-1", 1250),
                new Event(6, Action.Return, "R-1", 1250)
            });
            AssertEmpty(twice, Status.NoSolution);
            Assert.AreEqual(2, twice.FailedIndex);
        }

        [Test]
        public void InvalidInputNeverReturnsPartialJournal()
        {
            var events = TypicalEvents();
            AssertEmpty(GlazingRackDeposit.Evaluate(null), Status.InvalidInput);
            AssertEmpty(GlazingRackDeposit.Evaluate(new[] { new Event(1, Action.Issue, " ", 10) }),
                Status.InvalidInput);
            AssertEmpty(GlazingRackDeposit.Evaluate(new[] { new Event(1, Action.Issue, " R-1", 10) }),
                Status.InvalidInput);
            AssertEmpty(GlazingRackDeposit.Evaluate(new[] { new Event(1, Action.Issue, "R-1 ", 10) }),
                Status.InvalidInput);
            AssertEmpty(GlazingRackDeposit.Evaluate(new[] { new Event(-1, Action.Issue, "R-1", 10) }),
                Status.InvalidInput);
            AssertEmpty(GlazingRackDeposit.Evaluate(new[] { new Event(1, Action.Issue, "R-1", -1) }),
                Status.InvalidInput);
            AssertEmpty(GlazingRackDeposit.Evaluate(new[] { new Event(1, (Action)0, "R-1", 10) }),
                Status.InvalidInput);
            AssertEmpty(GlazingRackDeposit.Evaluate(new[]
            {
                new Event(8, Action.Issue, "R-1", 10),
                new Event(7, Action.Return, "R-1", 10)
            }), Status.InvalidInput);
            AssertEmpty(GlazingRackDeposit.Evaluate(new[]
            {
                new Event(1, Action.Issue, "R-1", long.MaxValue),
                new Event(2, Action.Issue, "R-2", 1)
            }), Status.InvalidInput);
            Assert.AreEqual(6, events.Length);
        }

        [Test]
        public void RepeatKeepsEventOrderAndLeavesInputsUnchanged()
        {
            var events = TypicalEvents();
            var copy = (Event[])events.Clone();
            var first = GlazingRackDeposit.Evaluate(events);
            var second = GlazingRackDeposit.Evaluate(events);
            Assert.AreEqual(Status.Settled, first.State);
            Assert.AreEqual(Status.Settled, second.State);
            Assert.AreEqual(first.RefundedGr, second.RefundedGr);
            Assert.AreEqual(first.OpenBalanceGr, second.OpenBalanceGr);
            Assert.AreEqual(first.Journal.Count, second.Journal.Count);
            for (int i = 0; i < first.Journal.Count; i++)
            {
                Assert.AreEqual(first.Journal[i].RefundGr, second.Journal[i].RefundGr);
                Assert.AreEqual(first.Journal[i].OpenBalanceGr, second.Journal[i].OpenBalanceGr);
                Assert.AreEqual(first.Journal[i].Event.RackId, second.Journal[i].Event.RackId);
                Assert.AreEqual(first.Journal[i].Open.Count, second.Journal[i].Open.Count);
            }

            CollectionAssert.AreEqual(copy, events);
            Assert.AreEqual("R-z", events[0].RackId);
            Assert.AreEqual(10L, events[0].Minute);
            Assert.AreEqual(1500L, events[0].RateGr);
            Assert.AreEqual(Action.Return, events[2].Kind);
            Assert.AreEqual(1900L, events[2].RateGr);
            Assert.AreEqual("R-z", first.Journal[0].Event.RackId);
            Assert.AreEqual("R-a", first.Journal[1].Event.RackId);
        }

        [Test]
        public void EmptyJournalSettlesAndSameMinuteKeepsInputOrder()
        {
            var empty = GlazingRackDeposit.Evaluate(Array.Empty<Event>());
            Assert.AreEqual(Status.Settled, empty.State);
            Assert.AreEqual(0, empty.Journal.Count);
            Assert.AreEqual(0L, empty.RefundedGr);
            Assert.AreEqual(0L, empty.OpenBalanceGr);
            Assert.IsNull(empty.FailedIndex);

            var sameMinute = GlazingRackDeposit.Evaluate(new[]
            {
                new Event(7, Action.Issue, "z", 2),
                new Event(7, Action.Issue, "A", 3),
                new Event(7, Action.Issue, "a", 0)
            });
            Assert.AreEqual(Status.Settled, sameMinute.State);
            Assert.AreEqual("z", sameMinute.Journal[0].Event.RackId);
            Assert.AreEqual("A", sameMinute.Journal[1].Event.RackId);
            Assert.AreEqual("a", sameMinute.Journal[2].Event.RackId);
            AssertOpen(sameMinute.Journal[2],
                ("A", 3L, 7L),
                ("a", 0L, 7L),
                ("z", 2L, 7L));
            Assert.AreEqual(5L, sameMinute.OpenBalanceGr);

            var late = GlazingRackDeposit.Evaluate(new[]
            {
                new Event(long.MaxValue, Action.Issue, "R-1", long.MaxValue),
                new Event(long.MaxValue, Action.Return, "R-1", 0)
            });
            Assert.AreEqual(Status.Settled, late.State);
            Assert.AreEqual(long.MaxValue, late.Journal[1].RefundGr);
            Assert.AreEqual(0L, late.OpenBalanceGr);
        }
    }
}
