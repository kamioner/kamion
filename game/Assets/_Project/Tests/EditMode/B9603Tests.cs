using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.ShuttleNetSpan;

namespace Game.Tests.EditMode
{
    // Fictional scenario dimensions in mm (WORKING_VALUE).
    public sealed class B9603Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void OrdersCourtsAndReportsEveryShortage()
        {
            var courts = new[] { new Court("D", 7000), new Court("B", 5500),
                new Court("C", 6000), new Court("A", 5000) };
            var nets = new[] { new Net("X", 5500, 6000), new Net("Y", 6000, 7000) };
            var result = Assign(Pallets, courts, nets);
            Assert.That(result.Status, Is.EqualTo(CargoFit.Verdict.Compatible));
            Assert.That(result.Assignment.Pairs, Is.EqualTo(new[] { ("B", "X"), ("C", "Y") }));
            Assert.That(result.Assignment.MissingCourtIds, Is.EqualTo(new[] { "A", "D" }));
        }

        [Test]
        public void ReservesUniversalNetForWiderCourt()
        {
            var result = Assign(Pallets, new[] { new Court("W", 6100), new Court("S", 5100) },
                new[] { new Net("A", 5000, 6200), new Net("Z", 5000, 6100) }).Assignment;
            Assert.That(result.Pairs, Is.EqualTo(new[] { ("S", "Z"), ("W", "A") }));
            Assert.That(result.MissingCourtIds, Is.Empty);
        }

        [Test]
        public void UsesOrdinalTiesAndPreservesInputs()
        {
            var courts = new[] { new Court("a", 5), new Court("Z", 5), new Court("z", 5) };
            var nets = new[] { new Net("b", 2, 6), new Net("Y", 1, 6) };
            var beforeCourts = courts.Clone();
            var beforeNets = nets.Clone();
            for (int i = 0; i < 2; i++)
            {
                var result = Assign(Pallets, courts, nets).Assignment;
                Assert.That(result.Pairs, Is.EqualTo(new[] { ("Z", "Y"), ("a", "b") }));
                Assert.That(result.MissingCourtIds, Is.EqualTo(new[] { "z" }));
            }
            Assert.That(courts, Is.EqualTo(beforeCourts));
            Assert.That(nets, Is.EqualTo(beforeNets));
        }

        [Test]
        public void DiscardsExpiredNetsWithoutOverflow()
        {
            var result = Assign(Pallets, new[] { new Court("L", int.MaxValue) },
                new[] { new Net("N", 1, int.MaxValue) }).Assignment;
            Assert.That(result.Pairs, Is.Empty);
            Assert.That(result.MissingCourtIds, Is.EqualTo(new[] { "L" }));
        }

        [Test]
        public void ChecksCargoBeforeInputs()
        {
            var unknown = Assign(null, null, null);
            var blocked = Assign(CargoFit.Feature.None, null, null);
            Assert.That(unknown.Status, Is.EqualTo(CargoFit.Verdict.Unknown));
            Assert.That(unknown.Assignment, Is.Null);
            Assert.That(blocked.Status, Is.EqualTo(CargoFit.Verdict.Incompatible));
            Assert.That(blocked.Assignment, Is.Null);
        }

        [Test]
        public void RejectsInvalidDataEvenWithoutDemand()
        {
            var c = new Court("C", 1);
            var n = new Net("N", 1, 2);
            var courts = Array.Empty<Court>();
            var nets = Array.Empty<Net>();
            Assert.Throws<ArgumentNullException>(() => Assign(Pallets, null, nets));
            Assert.Throws<ArgumentNullException>(() => Assign(Pallets, courts, null));
            Assert.Throws<ArgumentException>(() => Assign(Pallets, new[] { c, c }, nets));
            Assert.Throws<ArgumentException>(() => Assign(Pallets, courts, new[] { n, n }));
            Assert.Throws<ArgumentException>(() => Assign(Pallets, new[] { new Court(" ", 1) }, nets));
            Assert.Throws<ArgumentException>(() => Assign(Pallets, courts, new[] { new Net(null, 1, 2) }));
            Assert.Throws<ArgumentException>(() => Assign(Pallets, new[] { new Court("C", 0) }, nets));
            Assert.Throws<ArgumentException>(() => Assign(Pallets, courts, new[] { new Net("N", 0, 2) }));
            Assert.Throws<ArgumentException>(() => Assign(Pallets, courts, new[] { new Net("N", 2, 2) }));
            Assert.Throws<ArgumentException>(() => Assign(Pallets, courts, new[] { new Net("N", 2, 1) }));
        }
    }
}
