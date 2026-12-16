using System;
using System.Linq;
using Game.Gameplay;
using NUnit.Framework;
using P = Game.Gameplay.PalletOverlapPairs.Pallet;
using F = Game.Gameplay.CargoFit.Feature;

namespace Game.Tests.EditMode
{
    public class B1604Tests
    {
        // WORKING_VALUE
        [Test]
        public void DeclarationPrecedesGeometry()
        {
            var unknown = PalletOverlapPairs.Check(null, null, 0, 0);
            var incompatible = PalletOverlapPairs.Check(F.None, null, 0, 0);
            Assert.That(unknown.Status, Is.EqualTo(CargoFit.Verdict.Unknown));
            Assert.That(incompatible.Status, Is.EqualTo(CargoFit.Verdict.Incompatible));
            Assert.That(unknown.Pairs, Is.Empty);
            Assert.That(incompatible.Pairs, Is.Empty);
        }

        [Test]
        public void IncludesContainmentAndPartialOverlapButSkipsCornerAndEdgeContacts()
        {
            var layer = new[]
            {
                new P("C", 0, 0, 10, 10), new P("A", 2, 3, 4, 5), new P("B", 5, 6, 5, 4),
                new P("D", 10, 10, 2, 2), new P("E", 10, 0, 2, 10)
            };
            var original = layer.ToArray();
            var result = PalletOverlapPairs.Check(F.Pallets, layer, 12, 12);
            Assert.That(result.Status, Is.EqualTo(CargoFit.Verdict.Compatible));
            Assert.That(layer, Is.EqualTo(original));
            Assert.That(result.Pairs.Select(p => (p.FirstId, p.SecondId, p.AreaMm2)),
                Is.EqualTo(new[] { ("A", "B", 2L), ("A", "C", 20L), ("B", "C", 20L) }));
            var reversed = PalletOverlapPairs.Check(F.Pallets, original.Reverse().ToArray(), 12, 12);
            Assert.That(reversed.Pairs, Is.EqualTo(result.Pairs));
            Assert.That(PalletOverlapPairs.Check(F.Pallets, Array.Empty<P>(), 12, 12).Pairs, Is.Empty);
        }

        [Test]
        public void UsesLongAreaAndRejectsOverflowingEdge()
        {
            const int m = int.MaxValue;
            var layer = new[] { new P("a", 0, 0, m, m), new P("b", 0, 0, m, m) };
            var result = PalletOverlapPairs.Check(F.Pallets, layer, m, m);
            Assert.That(result.Pairs.Single().AreaMm2, Is.EqualTo((long)m * m));
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                PalletOverlapPairs.Check(F.Pallets, new[] { new P("A", m, 0, 1, 1) }, m, m));
        }

        [Test]
        public void RejectsInvalidLayerAndAmbiguousIds()
        {
            var a = new P("A", 0, 0, 1, 1);
            Assert.Throws<ArgumentNullException>(() => PalletOverlapPairs.Check(F.Pallets, null, 12, 12));
            Assert.Throws<ArgumentOutOfRangeException>(() => PalletOverlapPairs.Check(F.Pallets, new[] { a }, 0, 12));
            Assert.Throws<ArgumentException>(() => PalletOverlapPairs.Check(F.Pallets, new[] { a, a }, 12, 12));
            Assert.Throws<ArgumentException>(() =>
                PalletOverlapPairs.Check(F.Pallets, new[] { new P(" ", 0, 0, 1, 1) }, 12, 12));
            foreach (var p in new[] { new P("A", -1, 0, 1, 1), new P("A", 0, 0, 0, 1) })
                Assert.Throws<ArgumentOutOfRangeException>(() =>
                    PalletOverlapPairs.Check(F.Pallets, new[] { p }, 12, 12));
        }
    }
}
