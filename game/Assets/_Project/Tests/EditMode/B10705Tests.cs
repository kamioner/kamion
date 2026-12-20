using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.BirdingBinocularSpan;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: fictional spans and adjustment ranges in mm.
    public class B10705Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void OrdersPairsAndShortagesAndDiscardsExpiredRanges()
        {
            var result = Assign(Pallets | CargoFit.Feature.Refrigeration,
                new[] { ("D", 74), ("C", 65), ("B", 59), ("A", 50), ("E", 65) },
                new[] { ("long", 65, 72), ("expired", 51, 58), ("short", 55, 62) });
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Status);
            Assert.AreEqual(new[] { ("B", "short"), ("C", "long") }, result.Allocation.Pairs);
            Assert.AreEqual(new[] { "A", "E", "D" }, result.Allocation.Missing);
        }

        [Test]
        public void ReservesUniversalForWiderSpanAtClosedEndpoints()
        {
            var result = Assign(Pallets, new[] { ("wide", 75), ("small", 60) },
                new[] { ("all", 55, 75), ("limited", 60, 60) });
            Assert.AreEqual(new[] { ("small", "limited"), ("wide", "all") }, result.Allocation.Pairs);
            Assert.IsEmpty(result.Allocation.Missing);
        }

        [Test]
        public void OrdinalTiesRepeatWithoutChangingInputs()
        {
            var people = new[] { ("a", 61), ("Z", 61) };
            var stock = new[] { ("b", 55, 65), ("Y", 60, 65) };
            var first = Assign(Pallets, people, stock).Allocation;
            var second = Assign(Pallets, people, stock).Allocation;
            Assert.AreEqual(new[] { ("Z", "Y"), ("a", "b") }, first.Pairs);
            Assert.AreEqual(first.Pairs, second.Pairs);
            Assert.AreEqual(new[] { ("a", 61), ("Z", 61) }, people);
            Assert.AreEqual(new[] { ("b", 55, 65), ("Y", 60, 65) }, stock);
        }

        [Test]
        public void RejectsInvalidDataBeforeAllocation()
        {
            var people = new[] { ("p", 60) };
            var stock = new[] { ("s", 55, 65) };
            Assert.Throws<ArgumentNullException>(() => Assign(Pallets, null, stock));
            Assert.Throws<ArgumentNullException>(() => Assign(Pallets, people, null));
            Assert.Throws<ArgumentException>(() => Assign(Pallets, new[] { (" ", 60) }, stock));
            Assert.Throws<ArgumentException>(() => Assign(Pallets, new[] { ("p", 0) }, stock));
            Assert.Throws<ArgumentException>(() => Assign(Pallets, new[] { ("p", 60), ("p", 61) }, stock));
            Assert.Throws<ArgumentException>(() => Assign(Pallets, people, new[] { ("", 55, 60) }));
            Assert.Throws<ArgumentException>(() => Assign(Pallets, people, new[] { ("s", 0, 60) }));
            Assert.Throws<ArgumentException>(() => Assign(Pallets, people, new[] { ("s", 61, 60) }));
            Assert.Throws<ArgumentException>(() => Assign(Pallets, people, new[] { ("s", 55, 60), ("s", 61, 65) }));
        }

        [Test]
        public void ChecksShipmentFirst()
        {
            var unknown = Assign(null, null, null);
            var blocked = Assign(CargoFit.Feature.None, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Status);
            Assert.IsNull(unknown.Allocation);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, blocked.Status);
            Assert.IsNull(blocked.Allocation);
        }

        [Test]
        public void MaximumIntegerEndpointNeedsNoIncrement()
        {
            var result = Assign(Pallets, new[] { ("p", int.MaxValue) },
                new[] { ("s", 1, int.MaxValue) });
            Assert.AreEqual(new[] { ("p", "s") }, result.Allocation.Pairs);
        }
    }
}
