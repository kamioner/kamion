using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.OrchestraAccess;

namespace Game.Tests
{
    // WORKING_VALUE: synthetic routes and manifests.
    public class B4505Tests
    {
        const CargoFit.Feature Fit = CargoFit.Feature.Pallets;
        static readonly string[] Route = { "Z", "B", "A", "C" };
        static Lane Row(string id, params Pallet[] pallets) => new Lane(id, pallets);

        [Test]
        public void ForeignPalletBetweenTwoDeliveriesBlocksOnlyTheSecond()
        {
            var pallets = new[] { new Pallet("1", "Z"), new Pallet("2", "A"),
                new Pallet("3", "Z"), new Pallet("4", "C") };
            var snapshot = (Pallet[])pallets.Clone();
            var result = Check(Fit, Route, new[] { Row("L", pallets) });
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Status);
            Assert.AreEqual("Z", result.Plan.FirstBlockedHallId);
            Assert.AreEqual(1, result.Plan.Blockages.Count);
            CollectionAssert.AreEqual(new[] { "2" }, result.Plan.Blockages[0].PalletIds);
            CollectionAssert.AreEqual(snapshot, pallets);
        }

        [Test]
        public void EarliestStopWinsAcrossLanesAndEarlierDeliveriesAreGone()
        {
            var lanes = new[] {
                Row("c", new Pallet("1", "C"), new Pallet("2", "A")),
                Row("a", new Pallet("3", "Z"), new Pallet("4", "A"), new Pallet("5", "B")),
                Row("Z", new Pallet("z", "C"), new Pallet("a", "A"), new Pallet("6", "B")),
                Row("d", new Pallet("7", "B"), new Pallet("8", "C")) };
            var plan = Check(Fit, Route, lanes).Plan;
            Assert.AreEqual("B", plan.FirstBlockedHallId);
            Assert.AreEqual(2, plan.Blockages.Count);
            Assert.AreEqual("Z", plan.Blockages[0].LaneId);
            CollectionAssert.AreEqual(new[] { "z", "a" }, plan.Blockages[0].PalletIds);
            Assert.AreEqual("a", plan.Blockages[1].LaneId);
            CollectionAssert.AreEqual(new[] { "4" }, plan.Blockages[1].PalletIds);
            Assert.AreEqual("c", lanes[0].Id);
            CollectionAssert.AreEqual(new[] { "Z", "B", "A", "C" }, Route);
        }

        [Test]
        public void IndependentSortedLanesNeedNoMoves()
        {
            var plan = Check(Fit | CargoFit.Feature.Refrigeration, Route, new[] {
                Row("1", new Pallet("x", "C")), Row("2"),
                Row("3", new Pallet("X", "Z"), new Pallet("y", "Z")) }).Plan;
            Assert.IsNull(plan.FirstBlockedHallId);
            Assert.IsEmpty(plan.Blockages);
        }

        [Test]
        public void EmptyTripIsClear()
        {
            Assert.IsEmpty(Check(Fit, Array.Empty<string>(), Array.Empty<Lane>()).Plan.Blockages);
        }

        [TestCase(null, CargoFit.Verdict.Unknown)]
        [TestCase(8, CargoFit.Verdict.Unknown)]
        [TestCase(0, CargoFit.Verdict.Incompatible)]
        public void NoPlanOrManifestReadWithoutFit(int? flags, CargoFit.Verdict expected)
        {
            var result = Check((CargoFit.Feature?)flags, null, null);
            Assert.AreEqual(expected, result.Status);
            Assert.IsNull(result.Plan);
        }

        [Test]
        public void RejectsMissingAndDuplicateDefinitions()
        {
            var empty = Array.Empty<Lane>();
            Assert.Throws<ArgumentNullException>(() => Check(Fit, null, empty));
            Assert.Throws<ArgumentNullException>(() => Check(Fit, Route, null));
            Assert.Throws<ArgumentException>(() => Check(Fit, new[] { " " }, empty));
            Assert.Throws<ArgumentException>(() => Check(Fit, new[] { "A", "A" }, empty));
            Assert.Throws<ArgumentException>(() => Check(Fit, Route, new[] { Row("") }));
            Assert.Throws<ArgumentException>(() => Check(Fit, Route, new[] { new Lane("L", null) }));
            Assert.Throws<ArgumentException>(() => Check(Fit, Route, new[] { Row("L"), Row("L") }));
            Assert.Throws<ArgumentException>(() => Check(Fit, Route, new[] {
                Row("L", new Pallet("x", "B"), new Pallet("y", "Z")), Row("R", new Pallet("x", "A")) }));
        }

        [TestCase("", "A")]
        [TestCase("x", null)]
        [TestCase("x", "a")]
        public void RejectsBadPallet(string id, string hall)
        {
            Assert.Throws<ArgumentException>(() => Check(Fit, Route, new[] { Row("L", new Pallet(id, hall)) }));
        }
    }
}
