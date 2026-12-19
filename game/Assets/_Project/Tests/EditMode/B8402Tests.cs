using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.MicrofilmCanister;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: fictional dimensions in mm.
    public class B8402Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        private static readonly Canister Exact = new Canister("X", 104, 24);

        private static void Expect(Outcome result, Canister[] items, string id = null,
            int diameter = 100, int width = 20, int clearance = 2)
        {
            var choice = MicrofilmCanister.Select(Pallets, diameter, width, clearance, items);
            Assert.AreEqual(CargoFit.Verdict.Compatible, choice.Verdict);
            Assert.AreEqual(result, choice.Result);
            Assert.AreEqual(id, choice.CanisterId);
        }

        [Test]
        public void BothSidesOfEachAxisCount()
        {
            Expect(Outcome.Selected, new[] { Exact }, "X");
            Expect(Outcome.NoFit, new[] { new Canister("S", 110, 23) });
            Expect(Outcome.NoFit, new[] { new Canister("N", 103, 30) });
            Expect(Outcome.NoFit, new Canister[0]);
        }

        [Test]
        public void DiameterThenDepthThenOrdinalWithoutReordering()
        {
            var items = new[] { new Canister("A", 105, 24), new Canister("B", 104, 30),
                new Canister("a", 104, 25), new Canister("Z", 104, 25) };
            var original = (Canister[])items.Clone();
            Expect(Outcome.Selected, items, "Z");
            Expect(Outcome.Selected, items, "Z");
            for (int i = 0; i < items.Length; i++)
                Assert.AreEqual(original[i], items[i]);
            System.Array.Reverse(items);
            Expect(Outcome.Selected, items, "Z");
        }

        [Test]
        public void InvalidReelOrCatalog()
        {
            Expect(Outcome.InvalidData, null);
            Expect(Outcome.InvalidData, new[] { Exact }, diameter: 0);
            Expect(Outcome.InvalidData, new[] { Exact }, width: -1);
            Expect(Outcome.InvalidData, new[] { Exact }, clearance: -1);
            Expect(Outcome.InvalidData, new[] { Exact, new Canister("X", 1, 1) });
            Expect(Outcome.InvalidData, new[] { new Canister(" ", 104, 24) });
            Expect(Outcome.InvalidData, new[] { new Canister("D", 0, 24) });
            Expect(Outcome.InvalidData, new[] { new Canister("W", 104, -1) });
        }

        [Test]
        public void ClearanceCannotWrap()
        {
            var largest = new[] { new Canister("M", int.MaxValue, int.MaxValue) };
            Expect(Outcome.Selected, largest, "M", int.MaxValue, int.MaxValue, 0);
            Expect(Outcome.NoFit, largest, diameter: int.MaxValue);
            Expect(Outcome.NoFit, largest, width: int.MaxValue);
            Expect(Outcome.NoFit, largest, clearance: int.MaxValue);
        }

        [Test]
        public void CargoFitPrecedesValidation()
        {
            CheckBlocked(null, CargoFit.Verdict.Unknown);
            CheckBlocked((CargoFit.Feature)128, CargoFit.Verdict.Unknown);
            CheckBlocked(CargoFit.Feature.None, CargoFit.Verdict.Incompatible);
        }

        private static void CheckBlocked(CargoFit.Feature? declared, CargoFit.Verdict expected)
        {
            var choice = MicrofilmCanister.Select(declared, 0, 0, -1, null);
            Assert.AreEqual(expected, choice.Verdict);
            Assert.AreEqual(null, choice.Result);
            Assert.AreEqual(null, choice.CanisterId);
        }
    }
}
