using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.CrateDepositLots;
using static Game.Gameplay.CargoFit.Feature;

namespace Game.Tests.EditMode
{
    public class B1912Tests
    {
        [TestCase(5, 600, 3, 0)]
        [TestCase(10, 1050, 0, 2)]
        public void HistoricalRates(int count, int total, int remaining, int uncovered)
        {
            var lots = new[] { new Lot("B", "F", "K", 20, 5, 150), new Lot("A", "F", "K", 10, 3, 100) };
            var result = Calculate(Pallets, "F", "K", 30, count, lots);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Status);
            Assert.AreEqual(total, result.TotalGrosze);
            Assert.AreEqual(uncovered, result.Uncovered);
            Assert.AreEqual(2, result.Lines.Count);
            Assert.AreEqual("A", result.Lines[0].Source.Id);
            Assert.AreEqual(300, result.Lines[0].Grosze);
            Assert.AreEqual(0, result.Lines[0].Remaining);
            Assert.AreEqual(5 - remaining, result.Lines[1].Applied);
            Assert.AreEqual(remaining, result.Lines[1].Remaining);
            Assert.AreEqual("B", lots[0].Id);
            Assert.AreEqual(5, lots[0].OpenUnits);
        }

        [Test]
        public void ChecksDeclarationBeforeReadingLots()
        {
            Assert.AreEqual(CargoFit.Verdict.Unknown, Calculate(null, "F", "K", 30, 5, null).Status);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, Calculate(None, "F", "K", 30, 5, null).Status);
        }

        [Test]
        public void FiltersScopeAndBreaksTiesByOrdinalId()
        {
            var lots = new[]
            {
                new Lot("a", "F", "K", 30, 1, 7), new Lot("Z", "F", "K", 30, 1, 5),
                new Lot("x", "f", "K", 0, 1, 1), new Lot("y", "F", "k", 0, 1, 1),
                new Lot("z", "F", "K", 31, 1, 1)
            };
            var result = Calculate(Pallets, "F", "K", 30, 1, lots);
            Assert.AreEqual(2, result.Lines.Count);
            Assert.AreEqual(5, result.TotalGrosze);
            Assert.AreEqual(1, result.Lines[1].Remaining);
        }

        [Test]
        public void RejectsInvalidLotsAndOverflow()
        {
            void Run(params Lot[] lots) => Calculate(Pallets, "F", "K", 30, 2, lots);
            var b = new Lot("B", "F", "K", 20, 5, 150);
            Assert.Throws<ArgumentException>(() => Run(b, b));
            Assert.Throws<ArgumentException>(() => Run(new Lot("A", "F", "K", 0, 1, -1)));
            Assert.Throws<OverflowException>(() => Run(new Lot("A", "F", "K", 0, 2, long.MaxValue)));
            Assert.Throws<OverflowException>(() => Run(new Lot("A", "F", "K", 0, 1, long.MaxValue), b));
        }
    }
}
