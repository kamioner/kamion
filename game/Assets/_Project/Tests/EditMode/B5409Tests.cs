using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.PipeSealChain;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic IDs and simulation minutes around midnight.
    public class B5409Tests
    {
        const CargoFit.Feature P = CargoFit.Feature.Pallets;
        const ActionKind Move = ActionKind.Transfer, Swap = ActionKind.Replace;
        static readonly string[] Holders = { "A", "W", "a" };

        static Result Run(params Entry[] entries) =>
            Check(P, Holders, "W", "A", "01", 1439, 1442, entries).Operation.Value;

        static void Verify(Result result, Outcome status, Reason reason, int count,
            string holder, string seal, long minute)
        {
            Assert.AreEqual(status, result.Status);
            Assert.AreEqual(reason, result.Failure);
            Assert.AreEqual(count, result.Accepted);
            Assert.AreEqual(holder, result.LastCertain.Value.Holder);
            Assert.AreEqual(seal, result.LastCertain.Value.Seal);
            Assert.AreEqual(minute, result.LastCertain.Value.Minute);
        }

        [Test]
        public void AcrossMidnightRepeatable()
        {
            var entries = new[] {
                new Entry("z", Move, "A", "01", 1439, 1, "W"),
                new Entry("b", Swap, "W", "01", 1440, 0, newSeal: "02"),
                new Entry("a", Move, "W", "02", 1440, 2, "a")
            };
            var original = (Entry[])entries.Clone();
            var holders = (string[])Holders.Clone();
            Verify(Run(entries), Outcome.Complete, Reason.None, 3, "a", "02", 1442);
            Verify(Run(entries), Outcome.Complete, Reason.None, 3, "a", "02", 1442);
            CollectionAssert.AreEqual(original, entries);
            CollectionAssert.AreEqual(holders, Holders);
        }

        [Test]
        public void FitBeforeValidation()
        {
            foreach (CargoFit.Feature? feature in new CargoFit.Feature?[] { null, (CargoFit.Feature)128,
                CargoFit.Feature.None, CargoFit.Feature.LooseBulk })
            {
                var response = Check(feature, null, null, null, null, -1, -1, null);
                Assert.AreEqual(feature == null || feature == (CargoFit.Feature)128
                    ? CargoFit.Verdict.Unknown : CargoFit.Verdict.Incompatible, response.Fit);
                Assert.IsNull(response.Operation);
            }
            var ok = Check(P | CargoFit.Feature.Refrigeration, Holders, "W", "A", "01",
                1439, 1442, new Entry[0]);
            Assert.AreEqual(CargoFit.Verdict.Compatible, ok.Fit);
            Verify(ok.Operation.Value, Outcome.Complete, Reason.None, 0, "A", "01", 1439);
        }

        [Test]
        public void StopsAtFirstMismatch()
        {
            var first = new Entry("1", Move, "A", "01", 1439, 1, "W");
            Verify(Run(first, new Entry("2", Move, "A", "01", 1440, 1, "a"), default(Entry)),
                Outcome.Infeasible, Reason.WrongHolder, 1, "W", "01", 1440);
            Verify(Run(first, new Entry("2", Swap, "W", "1", 1440, 1, newSeal: "02")),
                Outcome.Infeasible, Reason.WrongSeal, 1, "W", "01", 1440);
            Verify(Run(first, new Entry("2", Swap, "W", "01", 1440, 1, newSeal: "02"),
                new Entry("3", Move, "W", "01", 1441, 1, "A")),
                Outcome.Infeasible, Reason.WrongSeal, 2, "W", "02", 1441);
            Verify(Run(first, first), Outcome.InvalidData, Reason.EventData, 1, "W", "01", 1440);
        }

        [Test]
        public void WorkshopAndNewNumberRequired()
        {
            Verify(Run(new Entry("1", Swap, "A", "01", 1439, 0, newSeal: "02")),
                Outcome.Infeasible, Reason.OutsideWorkshop, 0, "A", "01", 1439);
            Verify(Run(new Entry("1", Move, "A", "01", 1439, 0, "W"),
                new Entry("2", Swap, "W", "01", 1439, 0, newSeal: "01")),
                Outcome.Infeasible, Reason.SameSeal, 1, "W", "01", 1439);
        }

        [Test]
        public void WindowAndOverlap()
        {
            foreach (var e in new[] {
                new Entry("1", Move, "A", "01", 1438, 1, "W"),
                new Entry("1", Move, "A", "01", 1442, 0, "W"),
                new Entry("1", Move, "A", "01", 1441, 2, "W") })
                Verify(Run(e), Outcome.Infeasible, Reason.OutsideWindow, 0, "A", "01", 1439);
            Verify(Run(new Entry("1", Move, "A", "01", 1439, 2, "W"),
                new Entry("2", Move, "W", "01", 1440, 1, "A")),
                Outcome.Infeasible, Reason.OutsideWindow, 1, "W", "01", 1441);
        }

        [Test]
        public void InvalidEntries()
        {
            foreach (var e in new[] {
                new Entry(" ", Move, "A", "01", 1439, 1, "W"),
                new Entry("1", Move, "A", "01", 1439, 1, "X"),
                new Entry("1", Move, "A", "01", -1, 1, "W"),
                new Entry("1", Move, "A", "01", 1439, -1, "W"),
                new Entry("1", Move, "A", "01", long.MaxValue, 1, "W"),
                new Entry("1", Move, "A", "01", 1439, 1, "W", "02"),
                new Entry("1", Swap, "A", null, 1439, 1, newSeal: "02"),
                new Entry("1", Swap, "A", "01", 1439, 1),
                new Entry("1", (ActionKind)99, "A", "01", 1439, 1, newSeal: "02") })
                Verify(Run(e), Outcome.InvalidData, Reason.EventData, 0, "A", "01", 1439);
        }

        [Test]
        public void InvalidDefinitions()
        {
            var empty = new Entry[0];
            foreach (var response in new[] {
                Check(P, new[] { "A", "W", "W" }, "W", "A", "01", 0, 1, empty),
                Check(P, Holders, "X", "A", "01", 0, 1, empty),
                Check(P, Holders, "W", "X", "01", 0, 1, empty),
                Check(P, Holders, "W", "A", " ", 0, 1, empty),
                Check(P, Holders, "W", "A", "01", 1, 1, empty),
                Check(P, Holders, "W", "A", "01", -1, 1, empty),
                Check(P, Holders, "W", "A", "01", 0, 1, null) })
            {
                Assert.AreEqual(Outcome.InvalidData, response.Operation.Value.Status);
                Assert.AreEqual(Reason.Definition, response.Operation.Value.Failure);
                Assert.IsNull(response.Operation.Value.LastCertain);
            }
        }
    }
}
