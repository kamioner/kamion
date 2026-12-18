using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.LinenRelease;
using Feature = Game.Gameplay.CargoFit.Feature;
using Verdict = Game.Gameplay.CargoFit.Verdict;

namespace Game.Tests
{
    // WORKING_VALUE: sample sizes, pieces and simulation minutes.
    public class B3703Tests
    {
        const Feature Pallets = Feature.Pallets;

        [Test]
        public void PicksEarliestThenOrdinalAndSplitsAtDeparture()
        {
            var stock = new[]
            {
                new Batch("a", "M", 8, 10, true),
                new Batch("Z", "M", 2, 10, true),
                new Batch("z", "M", 1, 0, true)
            };
            var result = Plan(Pallets | Feature.Refrigeration, "M", 5, 10, stock);
            Assert.AreEqual(Verdict.Compatible, result.Fit);
            Assert.AreEqual(Outcome.Released, result.Status);
            Assert.AreEqual(0, result.MissingPieces);
            Assert.AreEqual(3, result.Picks.Count);
            Assert.AreEqual("z", result.Picks[0].BatchId);
            Assert.AreEqual(1, result.Picks[0].Pieces);
            Assert.AreEqual("Z", result.Picks[1].BatchId);
            Assert.AreEqual(2, result.Picks[1].Pieces);
            Assert.AreEqual("a", result.Picks[2].BatchId);
            Assert.AreEqual(2, result.Picks[2].Pieces);
            Assert.AreEqual("a", stock[0].Id);
            Assert.AreEqual(8, stock[0].Pieces);
        }

        [Test]
        public void ShortageIssuesNothing()
        {
            var result = Plan(Pallets, "M", 5, 10, new[]
            {
                new Batch("A", "M", 3, 10, true),
                new Batch("B", "M", 2, 11, true),
                new Batch("C", "M", 2, 0, false),
                new Batch("D", "m", 2, 0, true)
            });
            Assert.AreEqual(Outcome.Shortage, result.Status);
            Assert.AreEqual(2, result.MissingPieces);
            Assert.AreEqual(0, result.Picks.Count);
        }

        [Test]
        public void EmptyStockIsShortage()
        {
            var result = Plan(Pallets, "M", 1, 0, new Batch[0]);
            Assert.AreEqual(Outcome.Shortage, result.Status);
            Assert.AreEqual(1, result.MissingPieces);
            Assert.AreEqual(0, result.Picks.Count);
        }

        [Test]
        public void ExcessStockDoesNotOverflow()
        {
            var result = Plan(Pallets, "M", int.MaxValue, long.MaxValue, new[]
            {
                new Batch("B", "M", int.MaxValue, long.MaxValue, true),
                new Batch("A", "M", int.MaxValue, 0, true)
            });
            Assert.AreEqual(Outcome.Released, result.Status);
            Assert.AreEqual(1, result.Picks.Count);
            Assert.AreEqual("A", result.Picks[0].BatchId);
            Assert.AreEqual(int.MaxValue, result.Picks[0].Pieces);
        }

        [Test]
        public void UnknownSkipsValidation()
        {
            var result = Plan(null, null, 0, -1, null);
            Assert.AreEqual(Verdict.Unknown, result.Fit);
            Assert.AreEqual(Outcome.Blocked, result.Status);
            Assert.AreEqual(0, result.Picks.Count);
            Assert.AreEqual(Verdict.Unknown, Plan((Feature)9, null, 0, -1, null).Fit);
        }

        [Test]
        public void IncompatibleSkipsValidation()
        {
            var result = Plan(Feature.None, null, 0, -1, null);
            Assert.AreEqual(Verdict.Incompatible, result.Fit);
            Assert.AreEqual(Outcome.Blocked, result.Status);
            Assert.AreEqual(0, result.Picks.Count);
        }

        [Test]
        public void InvalidRequest()
        {
            var stock = new Batch[0];
            Assert.AreEqual(Outcome.InvalidData, Plan(Pallets, " ", 1, 0, stock).Status);
            Assert.AreEqual(Outcome.InvalidData, Plan(Pallets, "M", 0, 0, stock).Status);
            Assert.AreEqual(Outcome.InvalidData, Plan(Pallets, "M", -1, 0, stock).Status);
            Assert.AreEqual(Outcome.InvalidData, Plan(Pallets, "M", 1, -1, stock).Status);
            Assert.AreEqual(Outcome.InvalidData, Plan(Pallets, "M", 1, 0, null).Status);
        }

        [Test]
        public void ValidatesEveryDefinitionEvenAfterDemandIsMet()
        {
            var first = new Batch("A", "M", 1, 0, true);
            foreach (var bad in new[]
            {
                new Batch("A", "L", 1, 1, false),
                new Batch(" ", "M", 1, 0, true),
                new Batch("B", null, 1, 0, true),
                new Batch("B", "M", 0, 0, true),
                new Batch("B", "M", -1, 0, true),
                new Batch("B", "M", 1, -1, true)
            })
            {
                var result = Plan(Pallets, "M", 1, 0, new[] { first, bad });
                Assert.AreEqual(Outcome.InvalidData, result.Status);
                Assert.AreEqual(0, result.Picks.Count);
            }
        }
    }
}
