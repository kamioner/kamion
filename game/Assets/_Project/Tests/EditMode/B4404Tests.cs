using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.CeramicReserve;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: all sample quantities are whole cartons.
    public class B4404Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void GatePrecedesValidation()
        {
            var unknown = Evaluate(null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Fit);
            Assert.AreEqual(Outcome.NotEvaluated, unknown.Status);
            Assert.AreEqual(0, unknown.Rows.Count);
            var rejected = Evaluate(CargoFit.Feature.Refrigeration, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, rejected.Fit);
            Assert.AreEqual(Outcome.NotEvaluated, rejected.Status);
            Assert.AreEqual(0, rejected.Rows.Count);
        }

        [Test]
        public void SurplusStaysInItsBatch()
        {
            var input = new[] { new Batch("a", 20, 2, 3, 4), new Batch("Z", 10, 4, 2, 7) };
            var result = Evaluate(Pallets, input);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
            Assert.AreEqual(Outcome.Shortage, result.Status);
            Assert.AreEqual(2, result.Rows.Count);
            var first = result.Rows[0];
            Assert.AreEqual("Z", first.Id);
            Assert.AreEqual(2L, first.ReservedCartons);
            Assert.AreEqual(4L, first.FreeCartons);
            Assert.AreEqual(4L, first.IssueCartons);
            Assert.AreEqual(3L, first.OrderShortfallCartons);
            Assert.AreEqual(0L, first.ReserveShortfallCartons);
            Assert.AreEqual(15L, result.Rows[1].FreeCartons);
            Assert.AreEqual(4L, result.Rows[1].IssueCartons);
            Assert.AreEqual("a", input[0].Id);
            Assert.AreEqual(4L, Evaluate(Pallets, input).Rows[0].IssueCartons);
        }

        [Test]
        public void ReserveAloneCanBeShort()
        {
            var result = Evaluate(Pallets, new[] { new Batch("A", 8, 6, 5, 0) });
            Assert.AreEqual(Outcome.Shortage, result.Status);
            var row = result.Rows[0];
            Assert.AreEqual(2L, row.ReservedCartons);
            Assert.AreEqual(3L, row.ReserveShortfallCartons);
            Assert.AreEqual(0L, row.FreeCartons);
            Assert.AreEqual(0L, row.IssueCartons);
            Assert.AreEqual(0L, row.OrderShortfallCartons);
        }

        [Test]
        public void ExactFit()
        {
            var result = Evaluate(Pallets, new[] { new Batch("A", 10, 2, 3, 5) });
            Assert.AreEqual(Outcome.Fulfilled, result.Status);
            Assert.AreEqual(5L, result.Rows[0].IssueCartons);
            Assert.AreEqual(0L, result.Rows[0].OrderShortfallCartons);
        }

        [Test]
        public void AllBlockedAtMaximum()
        {
            const long max = long.MaxValue;
            var result = Evaluate(Pallets, new[] { new Batch("A", max, max, max, max) });
            Assert.AreEqual(Outcome.Shortage, result.Status);
            Assert.AreEqual(max, result.Rows[0].ReserveShortfallCartons);
            Assert.AreEqual(max, result.Rows[0].OrderShortfallCartons);
            Assert.AreEqual(0L, result.Rows[0].IssueCartons);
        }

        [Test]
        public void InvalidInputReturnsNoPartialRows()
        {
            Assert.AreEqual(Outcome.InvalidData, Evaluate(Pallets, null).Status);
            Assert.AreEqual(Outcome.InvalidData, Evaluate(Pallets, new Batch[0]).Status);
            foreach (var bad in new[]
            {
                default(Batch), new Batch("", 1, 0, 0, 0), new Batch(" ", 1, 0, 0, 0),
                new Batch("A", 2, 0, 0, 0), new Batch("B", 1, 2, 0, 0),
                new Batch("B", -1, 0, 0, 0), new Batch("B", 1, -1, 0, 0),
                new Batch("B", 1, 0, -1, 0), new Batch("B", 1, 0, 0, -1)
            })
            {
                var result = Evaluate(Pallets, new[] { new Batch("A", 1, 0, 0, 1), bad });
                Assert.AreEqual(Outcome.InvalidData, result.Status);
                Assert.AreEqual(0, result.Rows.Count);
            }
        }
    }
}
