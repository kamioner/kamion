using System;
using static Game.Gameplay.PalletZoneLoad;
using F = Game.Gameplay.CargoFit.Feature;
using V = Game.Gameplay.CargoFit.Verdict;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    public class B1608Tests
    {
        [Test]
        public void DeclarationFirst()
        {
            var unknown = Check(null, 0, 0, null, null);
            var none = Check(F.None, 0, 0, null, null);
            Assert.IsTrue(unknown.Status == V.Unknown && unknown.Loads.Count == 0 && unknown.HeaviestIndex == -1);
            Assert.IsTrue(none.Status == V.Incompatible && none.Loads.Count == 0 && none.HeaviestIndex == -1);
            Assert.IsTrue(Check((F)8, 0, 0, null, null).Status == V.Unknown);
        }

        [Test]
        public void Crossing()
        {
            var zones = new[] { new Zone(0, 1000, 100), new Zone(1000, 2000, 250) };
            var pallets = new[] { new Pallet(0, 750, 800, 1000, 400) };
            var result = Check(F.Pallets, 2000, 2000, zones, pallets);
            Assert.IsTrue(result.Status == V.Compatible && result.HeaviestIndex == 1);
            var a = result.Loads[0];
            var b = result.Loads[1];
            Assert.IsTrue(a.MassKg == 100 && !a.OverLimit && b.MassKg == 300 && b.OverLimit);
            Assert.IsTrue(a.MassKg + b.MassKg == 400 && pallets[0].YMm == 750 && zones[0].LimitKg == 100);
        }

        [Test]
        public void ThirdsAndContact()
        {
            var zones = new[] { new Zone(0, 1, 1), new Zone(1, 2, 1), new Zone(2, 3, 1) };
            var result = Check(F.Pallets, 2, 3, zones, new[] {
                new Pallet(0, 0, 1, 3, 1), new Pallet(1, 0, 1, 3, 2) });
            Assert.IsTrue(result.HeaviestIndex == 0);
            foreach (var load in result.Loads)
                Assert.IsTrue(load.Numerator == load.Denominator && !load.OverLimit);
            var thirds = Check(F.Pallets, 1, 3, zones, new[] { new Pallet(0, 0, 1, 3, 1) });
            foreach (var load in thirds.Loads)
                Assert.IsTrue(load.Numerator * 3 == load.Denominator);
        }

        [Test]
        public void LimitsAndBounds()
        {
            const int max = int.MaxValue;
            var zones = new[] { new Zone(0, max, max) };
            var result = Check(F.Pallets, max, max, zones, new[] {
                new Pallet(0, 0, max - 1, max, max), new Pallet(max - 1, 0, 1, max, max) });
            Assert.IsTrue(result.Loads[0].MassKg == 2L * max && result.Loads[0].OverLimit);
            Assert.Catch<ArgumentException>(() => Check(F.Pallets, max, max, zones, new[] { new Pallet(max, 0, 1, 1, 1) }));
            Assert.Catch<ArgumentException>(() => Check(F.Pallets, max, max, zones, new[] { new Pallet(0, max, 1, 1, 1) }));
        }

        [Test]
        public void InvalidData()
        {
            var empty = Array.Empty<Pallet>();
            var zones = new[] { new Zone(0, 3, 0) };
            Assert.IsTrue(Check(F.Pallets, 1, 3, zones, empty).HeaviestIndex == -1);
            Assert.Catch<ArgumentException>(() => Check(F.Pallets, 1, 3, new[] { new Zone(0, 1, 1), new Zone(2, 3, 1) }, empty));
            Assert.Catch<ArgumentException>(() => Check(F.Pallets, 1, 3, new[] { new Zone(0, 2, 1), new Zone(1, 3, 1) }, empty));
            Assert.Catch<ArgumentException>(() => Check(F.Pallets, 1, 3, new[] { new Zone(0, 2, 1) }, empty));
            Assert.Catch<ArgumentException>(() => Check(F.Pallets, 1, 3, new[] { new Zone(0, 3, -1) }, empty));
            Assert.Catch<ArgumentException>(() => Check(F.Pallets, 1, 3, zones, new[] { new Pallet(0, 0, 1, 1, 0) }));
            var p = new Pallet(0, 0, 1, 2, 1);
            Assert.Catch<ArgumentException>(() => Check(F.Pallets, 1, 3, zones, new[] { p, p }));
        }
    }
}
