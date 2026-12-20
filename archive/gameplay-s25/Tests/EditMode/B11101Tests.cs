using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.DartsBarrelWeight;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: fictional tournament inventory and requirements.
    public class B11101Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        private static readonly Player A = new Player("A", "T", 20, 24, 2);

        [Test]
        public void ClassifiesEveryRejectionAndReservesKitsOnce()
        {
            var players = new[] { A, new Player("B", "T", 20, 20, 1) };
            var kits = new[] {
                new Kit("z", "T", 20), new Kit("D", "X", 25, true),
                new Kit("W", "t", 22), new Kit("Z", "T", 20),
                new Kit("H", "T", 25), new Kit("L", "T", 19), new Kit("M", "T", 22)
            };
            var result = Allocate(Pallets, players, kits);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
            Assert.AreEqual(Outcome.Covered, result.Status);
            Assert.AreEqual(2, result.Results.Count);
            var first = result.Results[0];
            Assert.AreEqual("A", first.PlayerId);
            Assert.AreEqual("M,z", string.Join(",", first.Assigned));
            Assert.AreEqual("D", string.Join(",", first.Damaged));
            Assert.AreEqual("W", string.Join(",", first.WrongThread));
            Assert.AreEqual("H,L", string.Join(",", first.OutsideRange));
            Assert.AreEqual("B", result.Results[1].PlayerId);
            Assert.AreEqual("Z", string.Join(",", result.Results[1].Assigned));
            Assert.AreEqual("H,L,M", string.Join(",", result.Results[1].OutsideRange));
        }

        [Test]
        public void UpperLimitCompletesDemand()
        {
            var result = Allocate(Pallets, new[] { A }, new[] { new Kit("a", "T", 24), new Kit("b", "T", 20) });
            Assert.AreEqual(Outcome.Covered, result.Status);
            Assert.AreEqual(0, result.Results[0].Missing);
            Assert.AreEqual("a,b", string.Join(",", result.Results[0].Assigned));
        }

        [Test]
        public void BlocksBeforeValidation()
        {
            var unknown = Allocate(null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Fit);
            Assert.AreEqual(Outcome.Blocked, unknown.Status);
            Assert.IsNull(unknown.Results);
            var incompatible = Allocate(CargoFit.Feature.None, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatible.Fit);
            Assert.AreEqual(Outcome.Blocked, incompatible.Status);
            Assert.IsNull(incompatible.Results);
        }

        [Test]
        public void RejectsInvalidInputs()
        {
            var k = new Kit("k", "T", 20);
            var stock = new[] { k };
            Assert.AreEqual(Outcome.InvalidData, Allocate(Pallets, null, stock).Status);
            Assert.AreEqual(Outcome.InvalidData, Allocate(Pallets, new[] { A, A }, stock).Status);
            Assert.AreEqual(Outcome.InvalidData, Allocate(Pallets, new[] { A }, new[] { k, k }).Status);
            Assert.AreEqual(Outcome.InvalidData, Allocate(Pallets, new[] { A }, new[] { new Kit(" ", "T", 20) }).Status);
            Assert.AreEqual(Outcome.InvalidData, Allocate(Pallets, new[] { A }, new[] { new Kit("k", "T", 0) }).Status);
            foreach (var bad in new[] { new Player("A", "T", 24, 20, 1), new Player("A", "", 20, 24, 1),
                                       new Player("A", "T", 20, 24, 0) })
            {
                var result = Allocate(Pallets, new[] { bad }, stock);
                Assert.AreEqual(Outcome.InvalidData, result.Status);
                Assert.IsNull(result.Results);
            }
        }

        [Test]
        public void ShortageIsRepeatableWithoutMutatingInputsOrSummingDemand()
        {
            var players = new[] { new Player("a", "T", 20, 24, int.MaxValue), A };
            var kits = new[] { new Kit("b", "T", 24), new Kit("A", "T", 20) };
            for (int i = 0; i < 2; i++)
            {
                var result = Allocate(Pallets, players, kits);
                Assert.AreEqual(Outcome.Infeasible, result.Status);
                Assert.AreEqual("A,b", string.Join(",", result.Results[0].Assigned));
                Assert.AreEqual(int.MaxValue, result.Results[1].Missing);
                Assert.AreEqual(0, result.Results[1].Assigned.Count);
                Assert.AreEqual("a", players[0].Id);
                Assert.AreEqual("b", kits[0].Id);
            }
        }
    }
}
