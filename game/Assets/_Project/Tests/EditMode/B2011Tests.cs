using System;
using NUnit.Framework;
using static Game.Gameplay.ReceiptNoticeWindow;
using Feature = Game.Gameplay.CargoFit.Feature;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: receipt 23:59:50, deadline 00:00:10.
    public class B2011Tests
    {
        static readonly Attempt Failed = new Attempt("F", 86399, false);
        static readonly Attempt Edge = new Attempt("A", 86410, true);
        static readonly Attempt Later = new Attempt("B", 86411, true);

        [Test]
        public void CargoFitPrecedesValidation()
        {
            var unknown = Evaluate(null, -1, -1, -1, null);
            var incompatible = Evaluate(Feature.None, -1, -1, -1, null);
            Assert.AreEqual(State.Unknown, unknown.Status);
            Assert.AreEqual(State.Incompatible, incompatible.Status);
            Assert.IsNull(unknown.DeadlineSeconds);
            Assert.IsNull(incompatible.DeadlineSeconds);
        }

        [Test]
        public void MidnightAndFirstSuccessRespectCurrentTime()
        {
            var history = new[] { Later, Failed, Edge };
            var midnight = Evaluate(Feature.Pallets, 86390, 20, 86400, history);
            Assert.AreEqual(State.Open, midnight.Status);
            Assert.AreEqual(10L, midnight.RemainingSeconds);
            Assert.IsNull(midnight.FirstSuccess);
            foreach (long now in new long[] { 86410, 86412 })
            {
                var result = Evaluate(Feature.Pallets, 86390, 20, now, history);
                Assert.AreEqual(86410L, result.DeadlineSeconds);
                Assert.AreEqual(State.OnTime, result.Status);
                Assert.AreEqual("A", result.FirstSuccess.Value.Id);
                Assert.IsNull(result.RemainingSeconds);
            }
            CollectionAssert.AreEqual(new[] { Later, Failed, Edge }, history);
        }

        [Test]
        public void FailureLeavesCaseOpenAndLateSuccessClosesIt()
        {
            var history = new[] { Failed, Later };
            var edge = Evaluate(Feature.Pallets, 86390, 20, 86410, history);
            Assert.AreEqual(State.Open, edge.Status);
            Assert.AreEqual(0L, edge.RemainingSeconds);
            var overdue = Evaluate(Feature.Pallets, 86390, 20, 86412, new[] { Failed });
            Assert.AreEqual(State.Overdue, overdue.Status);
            Assert.AreEqual(-2L, overdue.RemainingSeconds);
            var late = Evaluate(Feature.Pallets, 86390, 20, 86412, history);
            Assert.AreEqual(State.Late, late.Status);
            Assert.AreEqual("B", late.FirstSuccess.Value.Id);
        }

        [Test]
        public void EqualTimesUseOrdinalId()
        {
            var result = Evaluate(Feature.Pallets, 86410, 0, 86410,
                new[] { new Attempt("a", 86410, true), Edge });
            Assert.AreEqual(State.OnTime, result.Status);
            Assert.AreEqual("A", result.FirstSuccess.Value.Id);
        }

        [Test]
        public void RejectsInvalidHistoryAndOverflow()
        {
            var history = new[] { Failed };
            Assert.Throws<OverflowException>(() => Evaluate(Feature.Pallets, long.MaxValue, 1, long.MaxValue, history));
            Assert.Throws<ArgumentNullException>(() => Evaluate(Feature.Pallets, 0, 0, 0, null));
            Assert.Throws<ArgumentOutOfRangeException>(() => Evaluate(Feature.Pallets, 0, -1, 0, history));
            Assert.Throws<ArgumentOutOfRangeException>(() => Evaluate(Feature.Pallets, 1, 0, 0, history));
            Assert.Throws<ArgumentException>(() => Evaluate(Feature.Pallets, 86400, 0, 86400, history));
            Assert.Throws<ArgumentException>(() => Evaluate(Feature.Pallets, 0, 0, 0, new[] { Edge, Edge }));
            Assert.Throws<ArgumentException>(() => Evaluate(Feature.Pallets, 0, 0, 0, new Attempt[1]));
        }
    }
}
