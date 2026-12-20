using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.ChessRent;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: all tariffs, identifiers and simulation times below.
    public class B5214Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void AggregatesOncePerSerialAndPreservesInput()
        {
            var sessions = new[] {
                new Session("late", "a", 1450, 1460),
                new Session("other", "Z", 1400, 1500),
                new Session("early", "a", 1430, 1440)
            };
            var original = (Session[])sessions.Clone();
            var first = Calculate(Pallets, sessions, 5, 15, 120, 250);
            var second = Calculate(Pallets, sessions, 5, 15, 120, 250);
            Assert.AreEqual(CargoFit.Verdict.Compatible, first.Fit);
            Assert.AreEqual(Status.Success, first.State);
            Assert.AreEqual(2, first.Bill.Lines.Count);
            Assert.AreEqual(("Z", 100L, 95L, 7L, 250L), first.Bill.Lines[0]);
            Assert.AreEqual(("a", 20L, 15L, 1L, 120L), first.Bill.Lines[1]);
            Assert.AreEqual(370, first.Bill.TotalGrosze);
            Assert.AreEqual(first.Bill.Lines, second.Bill.Lines);
            Assert.AreEqual(first.Bill.TotalGrosze, second.Bill.TotalGrosze);
            Assert.AreEqual(original, sessions);
        }

        [TestCase(4, 0)]
        [TestCase(5, 0)]
        [TestCase(6, 1)]
        [TestCase(19, 1)]
        [TestCase(20, 1)]
        [TestCase(21, 2)]
        public void TouchingIntervals(int end, int blocks)
        {
            var bill = Calculate(Pallets, new[] {
                new Session("1", "A", 0, 2), new Session("2", "A", 2, end)
            }, 5, 15, 120, 500).Bill;
            Assert.AreEqual(blocks, bill.Lines[0].Blocks);
            Assert.AreEqual(120 * blocks, bill.TotalGrosze);
        }

        [TestCase(9, 15)]
        [TestCase(0, 2)]
        public void DoubleBooking(int start, int end)
        {
            var result = Calculate(Pallets, new[] {
                new Session("1", "A", start, end), new Session("2", "A", 0, 10)
            }, 0, 1, 1, 10);
            Assert.AreEqual(Status.Overlap, result.State);
            Assert.IsNull(result.Bill);
        }

        [TestCase(null, CargoFit.Verdict.Unknown)]
        [TestCase(8, CargoFit.Verdict.Unknown)]
        [TestCase(0, CargoFit.Verdict.Incompatible)]
        public void CargoFirst(int? flags, CargoFit.Verdict verdict)
        {
            var result = Calculate((CargoFit.Feature?)flags, null, 0, 0, 0, 0);
            Assert.AreEqual(verdict, result.Fit);
            Assert.AreEqual(Status.CargoBlocked, result.State);
            Assert.IsNull(result.Bill);
        }

        [TestCase(" ", "A", 1, 2)]
        [TestCase("x", null, 1, 2)]
        [TestCase("dup", "B", 1, 2)]
        [TestCase("x", "A", -1, 2)]
        [TestCase("x", "A", 2, 2)]
        [TestCase("x", "A", 3, 2)]
        public void InvalidSession(string id, string serial, int start, int end)
        {
            var result = Calculate(Pallets, new[] {
                new Session("dup", "A", 0, 1), new Session(id, serial, start, end)
            }, 0, 1, 1, 10);
            Assert.AreEqual(Status.InvalidData, result.State);
            Assert.IsNull(result.Bill);
        }

        [TestCase(-1, 1, 1, 1)]
        [TestCase(0, 0, 1, 1)]
        [TestCase(0, 1, -1, 1)]
        [TestCase(0, 1, 1, -1)]
        public void InvalidTariff(int free, int block, int price, int cap)
        {
            Assert.AreEqual(Status.InvalidData,
                Calculate(Pallets, new Session[0], free, block, price, cap).State);
        }

        [Test]
        public void CapBeforeProductAndDetectTotalOverflow()
        {
            const long max = long.MaxValue;
            var a = new Session("1", "A", 0, max);
            var b = new Session("2", "B", 0, 1);
            var bill = Calculate(Pallets, new[] { a }, 0, 2, max, 10).Bill;
            Assert.AreEqual(max / 2 + 1, bill.Lines[0].Blocks);
            Assert.AreEqual(10, bill.TotalGrosze);
            var result = Calculate(Pallets, new[] { a, b }, 0, 1, 1, max);
            Assert.AreEqual(Status.Overflow, result.State);
            Assert.IsNull(result.Bill);
        }
    }
}
