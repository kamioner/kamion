using System;
using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.PuzzleDepotRecall;

namespace Game.Tests.EditMode
{
    public class B7611Tests
    {
        // WORKING_VALUE: all sheets belong to the same edition.
        private const CargoFit.Feature Vehicle = CargoFit.Feature.Pallets;
        private static readonly (string, string)[] Sheets =
            { ("a", "E"), ("Z", "E"), ("A", "E") };
        private static readonly Pack[] Boxes =
            { new Pack("b1", "a", "Z"), new Pack("b2", "Z"), new Pack("b3", "A") };
        private static readonly Pack[] Cartons =
            { new Pack("c1", "b1"), new Pack("c2", "b2"), new Pack("c3", "b3") };
        private static readonly Pack[] Pallets =
            { new Pack("p", "c1"), new Pack("P", "c2"), new Pack("clean", "c3") };

        [Test]
        public void TracesBothCausesInOrdinalOrderAndSkipsCleanPallet()
        {
            var events = new[] { "a", "Z", "a" };
            var result = Trace(Vehicle, Sheets, Boxes, Cartons, Pallets, events);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Status);
            Assert.AreEqual(2, result.Holds.Count);
            Assert.AreEqual("P", result.Holds[0].PalletId);
            CollectionAssert.AreEqual(new[] { "Z" }, result.Holds[0].DefectiveSheetIds);
            Assert.AreEqual("p", result.Holds[1].PalletId);
            CollectionAssert.AreEqual(new[] { "Z", "a" }, result.Holds[1].DefectiveSheetIds);
            CollectionAssert.AreEqual(new[] { "a", "Z", "a" }, events);
            Assert.AreEqual("p", Pallets[0].Id);
            CollectionAssert.AreEqual(new[] { "a", "Z" }, Boxes[0].Contents);
        }

        [Test]
        public void NoDefectsMeansSuccessfulEmptyResult()
        {
            var result = Trace(Vehicle, Sheets, Boxes, Cartons, Pallets, Array.Empty<string>());
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Status);
            Assert.IsEmpty(result.Holds);
        }

        [Test]
        public void MissingDeclarationStopsBeforeValidation()
        {
            var result = Trace(null, null, null, null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, result.Status);
            Assert.IsNull(result.Holds);
        }

        [Test]
        public void UnsupportedVehicleReturnsNoHolds()
        {
            var result = Trace(CargoFit.Feature.None, Sheets, Boxes, Cartons, Pallets, new[] { "a" });
            Assert.AreEqual(CargoFit.Verdict.Incompatible, result.Status);
            Assert.IsNull(result.Holds);
        }

        [Test]
        public void RejectsUnknownReferencesEvenOnCleanPaths()
        {
            var bad = new[] { new Pack("clean", "missing") };
            var events = Array.Empty<string>();
            Assert.Throws<ArgumentException>(() => Trace(Vehicle, Sheets, Boxes, Cartons, Pallets, new[] { "x" }));
            Assert.Throws<ArgumentException>(() => Trace(Vehicle, Sheets, bad, Cartons, Pallets, events));
            Assert.Throws<ArgumentException>(() => Trace(Vehicle, Sheets, Boxes, bad, Pallets, events));
            Assert.Throws<ArgumentException>(() => Trace(Vehicle, Sheets, Boxes, Cartons, bad, events));
        }

        [Test]
        public void RejectsRepeatedDefinitionsAndLinks()
        {
            var events = new[] { "a" };
            var sheets = new[] { ("a", "E"), ("a", "F"), ("A", "E"), ("Z", "E") };
            var pallets = new[] { Pallets[0], Pallets[0] };
            var links = new[] { new Pack("p", "c1", "c1") };
            Assert.Throws<ArgumentException>(() => Trace(Vehicle, sheets, Boxes, Cartons, Pallets, events));
            Assert.Throws<ArgumentException>(() => Trace(Vehicle, Sheets, Boxes, Cartons, pallets, events));
            Assert.Throws<ArgumentException>(() => Trace(Vehicle, Sheets, Boxes, Cartons, links, events));
        }

        [Test]
        public void RejectsMissingDataAndInvalidIds()
        {
            var events = Array.Empty<string>();
            var blank = new[] { new Pack(" ", "c1") };
            var empty = new[] { new Pack("p") };
            Assert.Throws<ArgumentNullException>(() => Trace(Vehicle, Sheets, Boxes, Cartons, Pallets, null));
            Assert.Throws<ArgumentException>(() => Trace(Vehicle, Sheets, Boxes, Cartons, blank, events));
            Assert.Throws<ArgumentException>(() => Trace(Vehicle, Sheets, Boxes, Cartons, empty, events));
        }
    }
}
