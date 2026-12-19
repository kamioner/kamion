using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.ArchiveRackOrder;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic manifests in bottom-to-top order.
    public class B8304Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        private static readonly string[] Stops = { "Z", "B", "A" };

        private static Rack Stack(string id, params string[] destinations)
        {
            var crates = new Crate[destinations.Length];
            for (int i = 0; i < crates.Length; i++)
                crates[i] = new Crate(id + i, destinations[i]);
            return new Rack(id, crates);
        }

        [Test]
        public void MultipleCratesForOneStop()
        {
            var racks = new[] { Stack("r", "A", "B", "Z", "Z"), Stack("s", "B", "Z") };
            var result = Check(Pallets, Stops, racks);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
            Assert.AreEqual(Outcome.Accessible, result.Result);
            Assert.IsNull(result.StopId);
            Assert.IsNull(result.RackId);
            Assert.IsNull(result.BlockingCrateId);
        }

        [TestCase("Z", "A", "B", "Z", "r2")]
        [TestCase("Z", "A", "Z", "Z", "r1")]
        [TestCase("B", "A", "Z", "B", "r1")]
        public void FirstPhysicalBlocker(string lower, string middle, string upper, string expected, string blocker)
        {
            var result = Check(Pallets, Stops, new[] { Stack("r", lower, middle, upper) });
            Assert.AreEqual(Outcome.Blocked, result.Result);
            Assert.AreEqual(expected, result.StopId);
            Assert.AreEqual("r", result.RackId);
            Assert.AreEqual(blocker, result.BlockingCrateId);
        }

        [Test]
        public void RouteBeforeOrdinalRackAndUppermostBlocker()
        {
            var later = Stack("0", "B", "A");
            var first = Stack("Z", "Z", "B", "A", "A");
            var other = Stack("a", "Z", "A");
            var result = Check(Pallets, Stops, new[] { later, other, first });
            Assert.AreEqual("Z", result.StopId);
            Assert.AreEqual("Z", result.RackId);
            Assert.AreEqual("Z3", result.BlockingCrateId);
            Assert.AreEqual(result, Check(Pallets, Stops, new[] { first, other, later }));
        }

        [Test]
        public void RepeatWithoutChangingInputs()
        {
            var stops = new[] { "Z", "A" };
            var crates = new[] { new Crate("x", "Z"), new Crate("y", "A") };
            var racks = new[] { new Rack("r", crates) };
            var before = Check(Pallets, stops, racks);
            Assert.AreEqual(before, Check(Pallets, stops, racks));
            CollectionAssert.AreEqual(new[] { "Z", "A" }, stops);
            Assert.AreSame(crates, racks[0].BottomToTop);
            CollectionAssert.AreEqual(new[] { new Crate("x", "Z"), new Crate("y", "A") }, crates);
        }

        [Test]
        public void CargoFitPrecedesValidation()
        {
            Gate(null, CargoFit.Verdict.Unknown);
            Gate((CargoFit.Feature)128, CargoFit.Verdict.Unknown);
            Gate(CargoFit.Feature.Refrigeration, CargoFit.Verdict.Incompatible);
        }

        private static void Gate(CargoFit.Feature? declared, CargoFit.Verdict expected)
        {
            var result = Check(declared, null, null);
            Assert.AreEqual(expected, result.Fit);
            Assert.IsNull(result.Result);
            Assert.IsNull(result.StopId);
            Assert.IsNull(result.RackId);
            Assert.IsNull(result.BlockingCrateId);
        }

        [Test]
        public void InvalidDefinitionsOverrideBlockage()
        {
            var r = Stack("r", "Z", "A");
            Invalid(null, r);
            Invalid(new string[0], r);
            Invalid(new[] { "Z", "A", "Z" }, r);
            Invalid(new[] { "Z", "A", " " }, r);
            Invalid(Stops, null);
            Invalid(Stops);
            Invalid(Stops, Stack("e"));
            Invalid(Stops, r, new Rack("s", null));
            Invalid(Stops, r, Stack(" ", "A"));
            Invalid(Stops, r, Stack("r"));
            Invalid(Stops, r, Stack("s", "missing"));
            Invalid(Stops, r, new Rack("s", new[] { new Crate("r0", "B") }));
            Invalid(Stops, r, new Rack("s", new[] { new Crate(null, "B") }));
        }

        private static void Invalid(string[] stops, params Rack[] racks)
        {
            var result = Check(Pallets, stops, racks);
            Assert.AreEqual(Outcome.InvalidData, result.Result);
            Assert.IsNull(result.StopId);
            Assert.IsNull(result.RackId);
            Assert.IsNull(result.BlockingCrateId);
        }
    }
}
