using System;
using Game.Gameplay;
using NUnit.Framework;
using F = Game.Gameplay.PaperOrder.Format;
using Feature = Game.Gameplay.CargoFit.Feature;
using Verdict = Game.Gameplay.CargoFit.Verdict;

namespace Game.Tests
{
    // All example quantities are WORKING_VALUE.
    public sealed class B6401Tests
    {
        private static F Sample => new F("A", 120, 9, 25, 55, 400);

        private static void CheckLine(PaperOrder.Line line, string id, long reams, long surplus)
        {
            Assert.AreEqual(id, line.Id);
            Assert.AreEqual(reams, line.Reams);
            Assert.AreEqual(surplus, line.SurplusSheets);
        }

        [Test]
        public void IncludesReserveAndStock()
        {
            var result = PaperOrder.Calculate(new[] { Sample }, Feature.Pallets | Feature.LooseBulk);
            Assert.AreEqual(Verdict.Compatible, result.Status);
            Assert.AreEqual(1, result.Lines.Count);
            CheckLine(result.Lines[0], "A", 3, 150);
        }

        [Test]
        public void ExactMultipleAndExactStock()
        {
            var lines = PaperOrder.Calculate(new[] {
                new F("A", 200, 5, 10, 10, 500),
                new F("B", 200, 5, 10, 1010, 500)
            }, Feature.Pallets).Lines;
            CheckLine(lines[0], "A", 2, 0);
            CheckLine(lines[1], "B", 0, 0);
        }

        [Test]
        public void OneSheetShortDespiteOtherStock()
        {
            var lines = PaperOrder.Calculate(new[] {
                new F("A", 100, 5, 1, 500, 500),
                new F("B", 100, 5, 0, 1500, 250),
                new F("C", 100, 5, 1, 0, 500)
            }, Feature.Pallets).Lines;
            CheckLine(lines[0], "A", 1, 499);
            CheckLine(lines[1], "B", 0, 1000);
            CheckLine(lines[2], "C", 2, 499);
        }

        [Test]
        public void StableOrdinalOrderWithoutMutation()
        {
            var input = new[] { new F("a", 1, 1, 0, 0, 1), Sample };
            for (int i = 0; i < 2; i++)
            {
                var lines = PaperOrder.Calculate(input, Feature.Pallets).Lines;
                CheckLine(lines[0], "A", 3, 150);
                CheckLine(lines[1], "a", 1, 0);
                Assert.AreEqual("a", input[0].Id);
                Assert.AreEqual("A", input[1].Id);
            }
        }

        [Test]
        public void BlockedTripsHaveNoResult()
        {
            foreach (var declaration in new Feature?[] { null, (Feature)8, Feature.None, Feature.Refrigeration })
            {
                var result = PaperOrder.Calculate(new[] { Sample }, declaration);
                var expected = declaration == null || declaration == (Feature)8
                    ? Verdict.Unknown : Verdict.Incompatible;
                Assert.AreEqual(expected, result.Status);
                Assert.IsNull(result.Lines);
            }
        }

        [Test]
        public void InvalidDefinitions()
        {
            Assert.Throws<ArgumentNullException>(() => PaperOrder.Calculate(null, Feature.Pallets));
            Assert.Throws<ArgumentException>(() => PaperOrder.Calculate(Array.Empty<F>(), Feature.Pallets));
            foreach (string id in new[] { null, "", " ", " A", "A" })
            {
                var input = new[] { Sample, new F(id, 1, 1, 0, 0, 1) };
                Assert.Throws<ArgumentException>(() => PaperOrder.Calculate(input, Feature.Pallets));
            }
        }

        [Test]
        public void InvalidQuantities()
        {
            foreach (var f in new[] {
                new F("A", 0, 1, 0, 0, 1), new F("A", 1, 0, 0, 0, 1),
                new F("A", 1, 1, -1, 0, 1), new F("A", 1, 1, 0, -1, 1),
                new F("A", 1, 1, 0, 0, 0)
            })
                Assert.Throws<ArgumentOutOfRangeException>(() => PaperOrder.Calculate(new[] { f }, Feature.Pallets));
        }

        [Test]
        public void OverflowAndSafeRounding()
        {
            const long max = long.MaxValue;
            foreach (var f in new[] { new F("A", max, 2, 0, 0, 1), new F("A", max, 1, 1, 0, 1) })
                Assert.Throws<OverflowException>(() => PaperOrder.Calculate(new[] { f }, Feature.Pallets));
            var lines = PaperOrder.Calculate(new[] { new F("A", max, 1, 0, 0, 2) }, Feature.Pallets).Lines;
            CheckLine(lines[0], "A", max / 2 + 1, 1);
        }
    }
}
