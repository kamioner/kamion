using System.Collections.Generic;
using NUnit.Framework;
using Game.Gameplay;
using Feature = Game.Gameplay.CargoFit.Feature;
using Verdict = Game.Gameplay.CargoFit.Verdict;
using Swap = Game.Gameplay.IceCreamCrateSwap;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: all fixture IDs and counts are synthetic.
    public class B3114Tests
    {
        const Feature Both = Feature.Pallets | Feature.Refrigeration;

        [Test]
        public void GatePrecedesInputValidation()
        {
            foreach (Feature? declaration in new Feature?[]
                { null, Feature.None, Feature.Pallets, Feature.Refrigeration, Feature.LooseBulk })
            {
                var result = Swap.Evaluate(declaration, null, null);
                Assert.AreEqual(declaration.HasValue ? Verdict.Incompatible : Verdict.Unknown, result.Fit);
                Assert.AreEqual(Swap.Outcome.NotEvaluated, result.Status);
                Assert.IsNull(result.Balances);
                Assert.AreEqual(0L, result.Returned);
            }
        }

        [Test]
        public void RepeatedVisitsKeepShopsSeparate()
        {
            var opening = new Dictionary<string, long> { ["A"] = 2, ["B"] = 7 };
            var visits = new[] { ("z", "A", 4L, 3L), ("y", "a", 5L, 1L), ("x", "A", 0L, 2L) };
            var result = Swap.Evaluate(Both, opening, visits);
            Assert.AreEqual(Verdict.Compatible, result.Fit);
            Assert.AreEqual(Swap.Outcome.Success, result.Status);
            Assert.AreEqual(6L, result.Returned);
            Assert.AreEqual(3, result.Balances.Count);
            Assert.AreEqual(1L, result.Balances["A"]);
            Assert.AreEqual(4L, result.Balances["a"]);
            Assert.AreEqual(7L, result.Balances["B"]);
            Assert.IsNull(result.FailedVisitId);
            Assert.AreEqual(2L, opening["A"]);
            Assert.AreEqual(2, opening.Count);
            Assert.AreEqual("z", visits[0].Item1);
        }

        [Test]
        public void LaterIssueCannotCoverEarlierExcess()
        {
            var opening = new Dictionary<string, long> { ["A"] = 2, ["B"] = 7 };
            var result = Swap.Evaluate(Both, opening, new[]
            {
                ("z", "A", 0L, 1L), ("y", "A", 0L, 2L), ("x", "A", 3L, 0L)
            });
            Assert.AreEqual(Swap.Outcome.NoSolution, result.Status);
            Assert.AreEqual("y", result.FailedVisitId);
            Assert.AreEqual(0L, result.Returned);
            Assert.IsNull(result.Balances);
            Assert.AreEqual(2L, opening["A"]);
        }

        [Test]
        public void RejectsMalformedDataAndOverflows()
        {
            var opening = new Dictionary<string, long> { ["A"] = 1 };
            const Swap.Outcome invalid = Swap.Outcome.InvalidInput;
            Assert.AreEqual(invalid, Swap.Evaluate(Both, null, null).Status);
            void Reject(params (string, string, long, long)[] visits)
            {
                Assert.AreEqual(invalid, Swap.Evaluate(Both, opening, visits).Status);
            }
            Reject((" ", "A", 0, 0));
            Reject(("v", "", 0, 0));
            Reject(("v", "A", -1, 0));
            Reject(("v", "A", 0, -1));
            Reject(("v", "A", 0, 0), ("v", "B", 0, 0));
            Reject(("v", "A", long.MaxValue, 0));
            Reject(("v", "B", long.MaxValue, long.MaxValue), ("w", "A", 0, 1));
            opening["A"] = -1;
            Reject();
        }
    }
}
