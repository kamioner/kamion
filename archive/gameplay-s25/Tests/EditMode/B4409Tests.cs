using Game.Gameplay;
using NUnit.Framework;
using Carton = Game.Gameplay.CeramicScan.Carton;
using Outcome = Game.Gameplay.CeramicScan.Outcome;

namespace Game.Tests
{
    // WORKING_VALUE: all carton codes, stops and scan sequences.
    public class B4409Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void MixedScansKeepOrderAndCountEachRepeatOnlyOnce()
        {
            var manifest = new[] { new Carton("a", "P"), new Carton("X", "p"),
                new Carton("Z", "P"), new Carton("A", "P"), new Carton("B", "P") };
            var scans = new[] { "X", "B", "?", "X", "A", "B", "?", "X" };
            var result = CeramicScan.Compare(Pallets, "P", manifest, scans);

            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
            Assert.AreEqual(Outcome.Compared, result.Status);
            CollectionAssert.AreEqual(new[] { "B", "A" }, result.Issued);
            CollectionAssert.AreEqual(new[] { "X" }, result.Foreign);
            CollectionAssert.AreEqual(new[] { "?" }, result.Unknown);
            CollectionAssert.AreEqual(new[] { "Z", "a" }, result.Missing);
            CollectionAssert.AreEqual(new[] { "X", "B", "?", "X" }, result.Repeated);
            CollectionAssert.AreEqual(new[] { "X", "B", "?", "X", "A", "B", "?", "X" }, scans);
            CollectionAssert.AreEqual(new[] { new Carton("a", "P"), new Carton("X", "p"),
                new Carton("Z", "P"), new Carton("A", "P"), new Carton("B", "P") }, manifest);
        }

        [Test]
        public void CompleteStop()
        {
            var result = CeramicScan.Compare(Pallets | CargoFit.Feature.Refrigeration,
                "P", new[] { new Carton("A", "P") }, new[] { "A" });
            Assert.AreEqual(Outcome.Compared, result.Status);
            CollectionAssert.AreEqual(new[] { "A" }, result.Issued);
            Assert.AreEqual(0, result.Missing.Count);
        }

        [Test]
        public void NoScansLeavesOnlyLocalCartonsMissing()
        {
            var result = CeramicScan.Compare(Pallets, "P",
                new[] { new Carton("A", "P"), new Carton("B", "Q") }, new string[0]);
            Assert.AreEqual(Outcome.Compared, result.Status);
            CollectionAssert.AreEqual(new[] { "A" }, result.Missing);
        }

        [Test]
        public void NoLocalCartonsStillReportsForeignRepeat()
        {
            var result = CeramicScan.Compare(Pallets, "P",
                new[] { new Carton("X", "Q") }, new[] { "X", "X" });
            Assert.AreEqual(Outcome.NoCartonsForStop, result.Status);
            Assert.AreEqual(0, result.Issued.Count);
            CollectionAssert.AreEqual(new[] { "X" }, result.Foreign);
            CollectionAssert.AreEqual(new[] { "X" }, result.Repeated);
        }

        [Test]
        public void UnknownSkipsValidation()
        {
            var result = CeramicScan.Compare(null, null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, result.Fit);
            Assert.AreEqual(Outcome.Skipped, result.Status);
        }

        [Test]
        public void IncompatibleSkipsValidation()
        {
            var result = CeramicScan.Compare(CargoFit.Feature.None, null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, result.Fit);
            Assert.AreEqual(Outcome.Skipped, result.Status);
        }

        [Test]
        public void RejectsDuplicateDefinitionsEvenAcrossStops()
        {
            var carton = new Carton("X", "P");
            Assert.AreEqual(Outcome.InvalidData, CeramicScan.Compare(Pallets, "P",
                new[] { carton, carton }, new string[0]).Status);
            Assert.AreEqual(Outcome.InvalidData, CeramicScan.Compare(Pallets, "P",
                new[] { carton, new Carton("X", "Q") }, new string[0]).Status);
        }

        [Test]
        public void RejectsMissingInputsAndBlankIdsWithoutPartialIssue()
        {
            var manifest = new[] { new Carton("X", "P") };
            var scans = new[] { "X" };
            Assert.AreEqual(Outcome.InvalidData, CeramicScan.Compare(Pallets, "P", null, scans).Status);
            Assert.AreEqual(Outcome.InvalidData, CeramicScan.Compare(Pallets, "P", manifest, null).Status);
            Assert.AreEqual(Outcome.InvalidData, CeramicScan.Compare(Pallets, " ", manifest, scans).Status);
            Assert.AreEqual(Outcome.InvalidData, CeramicScan.Compare(Pallets, "P",
                new[] { new Carton("", "P") }, scans).Status);
            Assert.AreEqual(Outcome.InvalidData, CeramicScan.Compare(Pallets, "P",
                new[] { new Carton("X", null) }, scans).Status);
            var result = CeramicScan.Compare(Pallets, "P", manifest, new[] { "X", " " });
            Assert.AreEqual(Outcome.InvalidData, result.Status);
            Assert.AreEqual(0, result.Issued.Count);
        }
    }
}
