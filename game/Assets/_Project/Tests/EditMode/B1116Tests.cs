using System;
using System.IO;
using Game.Gameplay;
using NUnit.Framework;
using Visit = Game.Gameplay.DeliveryReceipt.Visit;

namespace Game.Tests.EditMode
{
    public sealed class B1116Tests
    {
        // WORKING_VALUE: synthetic visits and payment in PLN.
        static DeliveryReceipt Paid(params Visit[] visits)
        {
            var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
            try
            {
                var ledger = new DeliveryLedger(path);
                var id = ledger.Accept("kurs", 0m);
                ledger.ConfirmUnload(id, 0m);
                var receipt = DeliveryReceipt.Find(ledger.Read(), id);
                Assert.AreEqual(DeliveryReceipt.Status.Paid, receipt.State);
                return visits.Length == 0 ? receipt : receipt.WithRoute(Guid.NewGuid(), visits);
            }
            finally
            {
                File.Delete(path);
                File.Delete(path + ".lock");
            }
        }

        static void Check(ReceiptRegionRuns.Run run, string region, int first, int last,
            string firstLabel, string lastLabel)
        {
            Assert.AreEqual(region, run.RegionId);
            Assert.AreEqual(first, run.FirstIndex);
            Assert.AreEqual(last, run.LastIndex);
            Assert.AreEqual(firstLabel, run.FirstLabel);
            Assert.AreEqual(lastLabel, run.LastLabel);
        }

        [Test]
        public void ReturnStartsAnotherRunAndPreservesVisits()
        {
            var input = new[] { new Visit("A", "Start"), new Visit("A", "Most"),
                new Visit("B", "Port"), new Visit("A", "Meta") };
            var receipt = Paid(input);
            var runs = ReceiptRegionRuns.Build(receipt);
            Assert.AreEqual(3, runs.Count);
            Check(runs[0], "A", 0, 1, "Start", "Most");
            Check(runs[1], "B", 2, 2, "Port", "Port");
            Check(runs[2], "A", 3, 3, "Meta", "Meta");
            CollectionAssert.AreEqual(input, receipt.Visits);
        }

        [Test]
        public void SharedLabelDoesNotMergeRegions()
        {
            var runs = ReceiptRegionRuns.Build(Paid(new Visit("A", "Plac"), new Visit("B", "Plac")));
            Assert.AreEqual(2, runs.Count);
            Check(runs[0], "A", 0, 0, "Plac", "Plac");
            Check(runs[1], "B", 1, 1, "Plac", "Plac");
        }

        [Test]
        public void NoVisitsMeansNoRuns()
        {
            Assert.IsEmpty(ReceiptRegionRuns.Build(Paid()));
            Assert.IsEmpty(ReceiptRegionRuns.Build(default));
        }
    }
}
