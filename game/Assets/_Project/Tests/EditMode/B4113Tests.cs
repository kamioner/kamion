using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.HoneyBreakage;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic deliveries and damage reports.
    public class B4113Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void CountsDistinctPositionsPerCartonInOrdinalOrder()
        {
            var cartons = new[] { new Carton("a", 1), new Carton("Z", 4), new Carton("A", 2) };
            var reports = new[] { new Report("Z", 4), new Report("a", 1),
                new Report("Z", 1), new Report("Z", 4) };
            var originalCartons = (Carton[])cartons.Clone();
            var originalReports = (Report[])reports.Clone();

            var result = Evaluate(Pallets | CargoFit.Feature.Refrigeration, cartons, reports);
            Assert.AreEqual(Status.Completed, result.Status);
            Assert.AreEqual(3, result.Receipts.Count);
            CheckRow(result.Receipts[0], "A", 2, 0);
            CheckRow(result.Receipts[1], "Z", 2, 2);
            CheckRow(result.Receipts[2], "a", 0, 1);
            Assert.AreEqual(originalCartons, cartons);
            Assert.AreEqual(originalReports, reports);
        }

        static void CheckRow(Receipt row, string id, int accepted, int missing)
        {
            Assert.AreEqual(id, row.CartonId);
            Assert.AreEqual(accepted, row.Accepted);
            Assert.AreEqual(missing, row.Missing);
        }

        [Test]
        public void HandlesMaximumCountsWithoutSummingAcrossCartons()
        {
            var result = Evaluate(Pallets, new[] { new Carton("A", int.MaxValue),
                new Carton("B", int.MaxValue) }, new[] { new Report("B", int.MaxValue) });
            Assert.AreEqual(Status.Completed, result.Status);
            CheckRow(result.Receipts[0], "A", int.MaxValue, 0);
            CheckRow(result.Receipts[1], "B", int.MaxValue - 1, 1);
        }

        [TestCase(null, Status.Unknown)]
        [TestCase((CargoFit.Feature)8, Status.Unknown)]
        [TestCase(CargoFit.Feature.None, Status.Incompatible)]
        [TestCase(CargoFit.Feature.LooseBulk, Status.Incompatible)]
        [TestCase(Pallets, Status.InvalidData)]
        public void ChecksFitBeforeReadingInputs(CargoFit.Feature? declared, Status expected)
        {
            var result = Evaluate(declared, null, null);
            Assert.AreEqual(expected, result.Status);
            Assert.AreEqual(0, result.Receipts.Count);
        }

        [TestCase("A", -1)]
        [TestCase("A", 0)]
        [TestCase("A", 3)]
        [TestCase("B", 1)]
        [TestCase(null, 1)]
        [TestCase("", 1)]
        [TestCase(" ", 1)]
        public void InvalidReportRejectsWholeDelivery(string id, int position)
        {
            var result = Evaluate(Pallets, new[] { new Carton("A", 2) },
                new[] { new Report("A", 1), new Report(id, position) });
            Assert.AreEqual(Status.InvalidData, result.Status);
            Assert.AreEqual(0, result.Receipts.Count);
        }

        [TestCase("A", 1)]
        [TestCase("B", 0)]
        [TestCase("B", -1)]
        [TestCase(null, 1)]
        [TestCase("", 1)]
        [TestCase(" ", 1)]
        public void RejectsInvalidOrDuplicateCarton(string id, int count)
        {
            var result = Evaluate(Pallets, new[] { new Carton("A", 1), new Carton(id, count) },
                Array.Empty<Report>());
            Assert.AreEqual(Status.InvalidData, result.Status);
            Assert.AreEqual(0, result.Receipts.Count);
        }

        [Test]
        public void DistinguishesEmptyDeliveryFromMissingData()
        {
            var empty = Evaluate(Pallets, Array.Empty<Carton>(), Array.Empty<Report>());
            Assert.AreEqual(Status.NoSolution, empty.Status);
            Assert.AreEqual(0, empty.Receipts.Count);
            Assert.AreEqual(Status.InvalidData, Evaluate(Pallets, null, Array.Empty<Report>()).Status);
            Assert.AreEqual(Status.InvalidData, Evaluate(Pallets, Array.Empty<Carton>(), null).Status);
            Assert.AreEqual(Status.InvalidData, Evaluate(Pallets, Array.Empty<Carton>(),
                new[] { new Report("A", 1) }).Status);
        }
    }
}
