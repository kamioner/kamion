using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.CeramicAisle;

namespace Game.Tests
{
    // WORKING_VALUE: all IDs, loads and routes below are synthetic.
    public class B4407Tests
    {
        private const CargoFit.Feature Fit = CargoFit.Feature.Pallets;

        [Test]
        public void SharedBlockerReturnsInOrderAndMovesAgain()
        {
            var load = new[] { new Pallet("z", "C"), new Pallet("1", "A"),
                new Pallet("a", "C"), new Pallet("2", "A"), new Pallet("3", "B"),
                new Pallet("4", "C") };
            var before = (Pallet[])load.Clone();
            var route = new[] { "A", "B", "B", "C" };
            var result = Check(Fit, new[] { new Lane("L", load) }, route);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
            Assert.AreEqual(Outcome.Success, result.Status);
            Assert.AreEqual(4L, result.TotalTemporary);
            Assert.AreEqual(4, result.Stops.Count);
            CollectionAssert.AreEqual(new[] { "z", "a" }, result.Stops[0].TemporaryPalletIds);
            CollectionAssert.AreEqual(new[] { "z", "a" }, result.Stops[1].TemporaryPalletIds);
            Assert.IsEmpty(result.Stops[2].TemporaryPalletIds);
            Assert.IsEmpty(result.Stops[3].TemporaryPalletIds);
            CollectionAssert.AreEqual(before, load);
            CollectionAssert.AreEqual(new[] { "A", "B", "B", "C" }, route);
        }

        [Test]
        public void EachLaneHasItsOwnCutoffInOrdinalLaneOrder()
        {
            var lanes = new[] {
                new Lane("a", new[] { new Pallet("x", "B"), new Pallet("1", "A") }),
                new Lane("Z", new[] { new Pallet("y", "B"), new Pallet("2", "A"), new Pallet("t", "B") }),
                new Lane("L", new[] { new Pallet("s", "B") }) };
            var result = Check(Fit | CargoFit.Feature.LooseBulk, lanes, new[] { "A", "B" });
            Assert.AreEqual(2L, result.TotalTemporary);
            CollectionAssert.AreEqual(new[] { "y", "x" }, result.Stops[0].TemporaryPalletIds);
            Assert.AreEqual("a", lanes[0].Id);
        }

        [Test]
        public void MissingDeclarationSkipsValidation()
        {
            var result = Check(null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, result.Fit);
            Assert.AreEqual(Outcome.NotEvaluated, result.Status);
            Assert.IsEmpty(result.Stops);
        }

        [Test]
        public void MissingEquipmentSkipsValidation()
        {
            var result = Check(CargoFit.Feature.None, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, result.Fit);
            Assert.AreEqual(Outcome.NotEvaluated, result.Status);
            Assert.AreEqual(0L, result.TotalTemporary);
        }

        [Test]
        public void IncompleteRouteHasNoSolution()
        {
            var load = new[] { new Pallet("1", "a"), new Pallet("2", "A") };
            var result = Check(Fit, new[] { new Lane("L", load) }, new[] { "A" });
            Assert.AreEqual(Outcome.NoSolution, result.Status);
            Assert.IsEmpty(result.Stops);
            Assert.AreEqual(0L, result.TotalTemporary);
        }

        [Test]
        public void RejectsDuplicateDefinitions()
        {
            var lane = new Lane("L", new[] { new Pallet("1", "A") });
            var route = new[] { "A" };
            Assert.AreEqual(Outcome.InvalidData, Check(Fit, new[] { lane, new Lane("L", new Pallet[0]) }, route).Status);
            Assert.AreEqual(Outcome.InvalidData, Check(Fit, new[] { lane, new Lane("R", lane.FromDoor) }, route).Status);
        }

        [Test]
        public void RejectsMissingIdsAndCollections()
        {
            var route = new[] { "A" };
            Assert.AreEqual(Outcome.InvalidData, Check(Fit, null, route).Status);
            Assert.AreEqual(Outcome.InvalidData, Check(Fit, new Lane[0], null).Status);
            Assert.AreEqual(Outcome.InvalidData, Check(Fit, new Lane[0], new[] { " " }).Status);
            Assert.AreEqual(Outcome.InvalidData, Check(Fit, new[] { new Lane("L", null) }, route).Status);
            Assert.AreEqual(Outcome.InvalidData, Check(Fit, new[] { new Lane("", new Pallet[0]) }, route).Status);
            foreach (var bad in new[] { new Pallet(null, "A"), new Pallet("1", " ") })
                Assert.AreEqual(Outcome.InvalidData, Check(Fit, new[] { new Lane("L", new[] { bad }) }, route).Status);
        }
    }
}
