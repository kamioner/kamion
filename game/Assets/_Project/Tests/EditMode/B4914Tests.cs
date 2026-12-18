using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.ParquetCredit;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: all invoice amounts, IDs and simulation minutes.
    public class B4914Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        static readonly Line[] Invoice = {
            new Line("a", "oak", 1205, 1441, "X", "Y"),
            new Line("A", "oak", 903, 1440, "x", "z")
        };
        static readonly string[] Empty = new string[0];

        [Test]
        public void UsesOriginalPricesAndInclusiveBounds()
        {
            var events = new[] {
                new Request("A", "x", 1439, false),
                new Request("a", "X", 1441, false),
                new Request("A", "z", 1441, false)
            };
            var result = Evaluate(Pallets, 1439, Invoice, Empty, events);
            Assert.AreEqual(Status.Ready, result.Status);
            Assert.AreEqual(2108L, result.Plan.TotalGrosz);
            Assert.AreEqual(903L, result.Plan.Decisions[0].Grosz);
            Assert.AreEqual(1205L, result.Plan.Decisions[1].Grosz);
            Assert.AreEqual(0L, result.Plan.Decisions[2].Grosz);
            Assert.AreEqual(Reason.Late, result.Reasons[2]);
        }

        [Test]
        public void OnlyAcceptanceConsumesIdAndReplayIsStable()
        {
            var history = new[] { "Y" };
            var events = new[] {
                new Request("a", "Y", 1440, false),
                new Request("a", "x", 1440, false),
                new Request("A", "x", 1440, false),
                new Request("A", "x", 1440, false)
            };
            for (int i = 0; i < 2; i++)
            {
                var result = Evaluate(Pallets, 1439, Invoice, history, events);
                Assert.AreEqual(903L, result.Plan.TotalGrosz);
                Assert.AreEqual(Reason.AlreadyReturned, result.Reasons[0]);
                Assert.AreEqual(Reason.WrongLine, result.Reasons[1]);
                Assert.AreEqual(Reason.Accepted, result.Reasons[2]);
                Assert.AreEqual(Reason.AlreadyReturned, result.Reasons[3]);
            }
            Assert.AreEqual("Y", history[0]);
            Assert.AreEqual("a", events[1].LineId);
            Assert.AreEqual("X", Invoice[0].PackIds[0]);
        }

        [Test]
        public void AllRefusedStillExplainsEachEvent()
        {
            var result = Evaluate(Pallets, 1439, Invoice, Empty, new[] {
                new Request("a", "X", 1438, false),
                new Request("a", "X", 1439, true),
                new Request("a", "?", 1440, false),
                new Request("?", "x", 1440, false)
            });
            Assert.AreEqual(Status.Infeasible, result.Status);
            Assert.IsNull(result.Plan);
            Assert.AreEqual(Reason.TooEarly, result.Reasons[0]);
            Assert.AreEqual(Reason.Opened, result.Reasons[1]);
            Assert.AreEqual(Reason.UnknownPack, result.Reasons[2]);
            Assert.AreEqual(Reason.UnknownLine, result.Reasons[3]);
            Assert.AreEqual(Status.Infeasible, Evaluate(Pallets, 0, Invoice, Empty, new Request[0]).Status);
        }

        [Test]
        public void ChecksVehicleFirst()
        {
            var unknown = Evaluate(null, -1, null, null, null);
            var missing = Evaluate(CargoFit.Feature.None, -1, null, null, null);
            Assert.AreEqual(Status.Unknown, unknown.Status);
            Assert.IsNull(unknown.Plan);
            Assert.AreEqual(Status.Incompatible, missing.Status);
            Assert.IsNull(missing.Plan);
            Assert.AreEqual(Status.Unknown, Evaluate((CargoFit.Feature)128, 0, null, null, null).Status);
        }

        [Test]
        public void InvalidDefinitions()
        {
            foreach (var bad in new[] {
                new Line("a", "oak", 1, 10, "new"),
                new Line("b", "oak", 1, 10, "X"),
                new Line("b", "oak", 1, 10, "q", "q"),
                new Line(" ", "oak", 1, 10, "q"),
                new Line("b", null, 1, 10, "q"),
                new Line("b", "oak", 1, 10, ""),
                new Line("b", "oak", 0, 10, "q"),
                new Line("b", "oak", 1, 9, "q"),
                new Line("b", "oak", 1, 10)
            })
                Assert.AreEqual(Status.InvalidData, Evaluate(Pallets, 10,
                    new[] { Invoice[0], bad }, Empty, new Request[0]).Status);
        }

        [Test]
        public void InvalidHistoryOrEventCancelsWholePlan()
        {
            var valid = new Request("a", "X", 10, false);
            foreach (var history in new[] { new[] { "X", "X" }, new[] { "?" }, new[] { "" } })
                Assert.AreEqual(Status.InvalidData, Evaluate(Pallets, 0, Invoice, history, new[] { valid }).Status);
            foreach (var bad in new[] { default(Request), new Request("a", "", 0, false),
                new Request("a", "X", -1, false) })
            {
                var result = Evaluate(Pallets, 0, Invoice, Empty, new[] { valid, bad });
                Assert.AreEqual(Status.InvalidData, result.Status);
                Assert.IsNull(result.Plan);
            }
            Assert.AreEqual(Status.InvalidData, Evaluate(Pallets, -1, Invoice, Empty, new[] { valid }).Status);
            Assert.AreEqual(Status.InvalidData, Evaluate(Pallets, 0, null, Empty, new[] { valid }).Status);
        }

        [Test]
        public void ExactMaximumAndOverflow()
        {
            var lines = new[] { new Line("a", "oak", long.MaxValue, long.MaxValue, "X", "Y") };
            var x = new Request("a", "X", long.MaxValue, false);
            var y = new Request("a", "Y", long.MaxValue, false);
            Assert.AreEqual(long.MaxValue, Evaluate(Pallets, 0, lines, Empty, new[] { x }).Plan.TotalGrosz);
            var result = Evaluate(Pallets, 0, lines, Empty, new[] { x, y });
            Assert.AreEqual(Status.InvalidData, result.Status);
            Assert.IsNull(result.Plan);
        }
    }
}
