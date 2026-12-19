using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.PuzzleDepotRelease;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: all sample times are continuous simulation minutes.
    public class B7608Tests
    {
        const CargoFit.Feature Truck = CargoFit.Feature.Pallets;

        [Test]
        public void MidnightAndIndependentPallets()
        {
            var pallets = new[] {
                new Pallet("b", 1430, 1445, 15),
                new Pallet("a", 1445, 1400, 15),
                new Pallet("c", 1430, 1446, 15)
            };
            var result = Evaluate(Truck, pallets, new[] { new Window("night", 1420, 1460) });
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Status);
            Assert.AreEqual(3, result.Plan.Count);
            Assert.AreEqual(1445L, result.Plan["b"].Value.Start);
            Assert.AreEqual(1460L, result.Plan["b"].Value.End);
            Assert.AreEqual(1445L, result.Plan["a"].Value.Start);
            Assert.IsFalse(result.Plan["c"].HasValue);
            Assert.AreEqual("b", pallets[0].Id);
        }

        [Test]
        public void FallsBackToEarliestWholeWindowAndBreaksTieOrdinally()
        {
            var windows = new[] {
                new Window("late", 90, 120), new Window("a", 40, 70),
                new Window("Z", 40, 60), new Window("short", 0, 30)
            };
            var plan = Evaluate(Truck, new[] { new Pallet("p", 0, 11, 20) }, windows).Plan;
            Assert.AreEqual("Z", plan["p"].Value.WindowId);
            Assert.AreEqual(40L, plan["p"].Value.Start);
            Assert.AreEqual("late", windows[0].Id);
        }

        [Test]
        public void NoWindowsIsValid()
        {
            var plan = Evaluate(Truck, new[] { new Pallet("p", 0, 0, 1) }, Array.Empty<Window>()).Plan;
            Assert.IsFalse(plan["p"].HasValue);
        }

        [Test]
        public void EndNeverWraps()
        {
            var plan = Evaluate(Truck, new[] {
                new Pallet("A", long.MaxValue - 1, 0, 1),
                new Pallet("a", long.MaxValue - 1, 0, 2)
            }, new[] { new Window("w", 0, long.MaxValue) }).Plan;
            Assert.AreEqual(long.MaxValue, plan["A"].Value.End);
            Assert.IsFalse(plan["a"].HasValue);
        }

        [Test]
        public void InvalidDefinitions()
        {
            var p = new Pallet("p", 0, 0, 1);
            var w = new Window("w", 0, 1);
            Assert.Throws<ArgumentException>(() => Evaluate(Truck, new[] { p, p }, new[] { w }));
            Assert.Throws<ArgumentException>(() => Evaluate(Truck, new[] { p }, new[] { w, w }));
            Assert.Throws<ArgumentException>(() => Evaluate(Truck, new[] { new Pallet(" ", 0, 0, 1) }, new[] { w }));
            Assert.Throws<ArgumentException>(() => Evaluate(Truck, new[] { new Pallet("p", -1, 0, 1) }, new[] { w }));
            Assert.Throws<ArgumentException>(() => Evaluate(Truck, new[] { new Pallet("p", 0, -1, 1) }, new[] { w }));
            Assert.Throws<ArgumentException>(() => Evaluate(Truck, new[] { new Pallet("p", 0, 0, 0) }, new[] { w }));
            Assert.Throws<ArgumentException>(() => Evaluate(Truck, new[] { p }, new[] { new Window(null, 0, 1) }));
            Assert.Throws<ArgumentException>(() => Evaluate(Truck, new[] { p }, new[] { new Window("w", -1, 1) }));
            Assert.Throws<ArgumentException>(() => Evaluate(Truck, new[] { p }, new[] { new Window("w", 1, 1) }));
            Assert.Throws<ArgumentException>(() => Evaluate(Truck, new[] { p }, new[] { new Window("w", 5, 1) }));
            Assert.Throws<ArgumentNullException>(() => Evaluate(Truck, null, new[] { w }));
            Assert.Throws<ArgumentNullException>(() => Evaluate(Truck, new[] { p }, null));
        }

        [Test]
        public void MissingDeclaration()
        {
            var result = Evaluate(null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, result.Status);
            Assert.IsNull(result.Plan);
        }

        [Test]
        public void NoPalletSupport()
        {
            var result = Evaluate(CargoFit.Feature.Refrigeration, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, result.Status);
            Assert.IsNull(result.Plan);
        }
    }
}
