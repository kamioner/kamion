using System;
using System.Linq;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.ReliefMapEdition;

namespace Game.Tests.EditMode
{
    // Fictional order and stock values: WORKING_VALUE.
    public class B8801Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void MissingCornerFallsBackAndIgnoresStockOrder()
        {
            var stock = new[]
            {
                new Panel("D", 2, 1, 1), new Panel("a", 2, 0, 0),
                new Panel("C", 2, 1, 0), new Panel("B", 2, 0, 1),
                new Panel("J", 3, 0, 0), new Panel("K", 3, 0, 1),
                new Panel("L", 3, 1, 0), new Panel("M", 3, 1, 0),
                new Panel("Z", 2, 0, 0)
            };
            var snapshot = stock.ToArray();
            var result = Select(Pallets, 2, 2, stock);
            Assert.IsTrue(result.Verdict == CargoFit.Verdict.Compatible);
            Assert.IsTrue(result.Status == Outcome.Selected);
            Assert.IsTrue(result.Edition == 2);
            Assert.IsTrue(result.PanelIds.SequenceEqual(new[] { "Z", "B", "C", "D" }));
            Assert.IsTrue(stock.SequenceEqual(snapshot));
            var repeat = Select(Pallets, 2, 2, stock.Reverse().ToArray());
            Assert.IsTrue(repeat.Edition == result.Edition);
            Assert.IsTrue(repeat.PanelIds.SequenceEqual(result.PanelIds));
        }

        [Test]
        public void HighestCompleteEditionWinsOnSingleCell()
        {
            var stock = new[] { new Panel("Z", int.MaxValue, 0, 0), new Panel("A", 1, 0, 0) };
            var result = Select(Pallets, 1, 1, stock);
            Assert.IsTrue(result.Edition == int.MaxValue);
            Assert.IsTrue(result.PanelIds.Single() == "Z");
        }

        [Test]
        public void NeverMixesEditionsOrAllocatesAnEmptyGrid()
        {
            var stock = new[] { new Panel("A", 1, 0, 0), new Panel("B", 2, 0, 1) };
            var result = Select(Pallets, 1, 2, stock);
            Assert.IsTrue(result.Status == Outcome.Infeasible);
            Assert.IsTrue(result.Edition == null && result.PanelIds.Count == 0);
            Assert.IsTrue(Select(Pallets, int.MaxValue, 1, Array.Empty<Panel>()).Status == Outcome.Infeasible);
        }

        [Test]
        public void CargoFitPrecedesValidation()
        {
            var unknown = Select(null, 0, 0, null);
            var incompatible = Select(CargoFit.Feature.None, 0, 0, null);
            Assert.IsTrue(unknown.Verdict == CargoFit.Verdict.Unknown);
            Assert.IsTrue(incompatible.Verdict == CargoFit.Verdict.Incompatible);
            Assert.IsTrue(unknown.Status == Outcome.Skipped && incompatible.Status == Outcome.Skipped);
            Assert.IsTrue(unknown.PanelIds.Count == 0 && incompatible.PanelIds.Count == 0);
        }

        [Test]
        public void RejectsInvalidOrderAndStockEvenAfterCompletion()
        {
            var valid = new Panel("A", 1, 0, 0);
            var stock = new[] { valid };
            Assert.IsTrue(Select(Pallets, 1, 1, null).Status == Outcome.InvalidData);
            Assert.IsTrue(Select(Pallets, 0, 1, stock).Status == Outcome.InvalidData);
            Assert.IsTrue(Select(Pallets, 1, -1, stock).Status == Outcome.InvalidData);
            Assert.IsTrue(Select(Pallets, int.MaxValue, 2, stock).Status == Outcome.InvalidData);
            foreach (var bad in new[]
            {
                new Panel("A", 2, 0, 0), new Panel(" ", 1, 0, 0),
                new Panel(null, 1, 0, 0), new Panel("B", 0, 0, 0),
                new Panel("B", 1, -1, 0), new Panel("B", 1, 1, 0),
                new Panel("B", 1, 0, -1), new Panel("B", 1, 0, 1)
            })
            {
                var result = Select(Pallets, 1, 1, new[] { valid, bad });
                Assert.IsTrue(result.Status == Outcome.InvalidData);
                Assert.IsTrue(result.Edition == null && result.PanelIds.Count == 0);
            }
        }
    }
}
