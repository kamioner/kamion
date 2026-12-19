using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.BowlingPinSets;

namespace Game.Tests.EditMode
{
    public sealed class B6704Tests
    {
        // WORKING_VALUE: all sample IDs, classifications and set sizes.
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        private static Pin P(string id, string model = "A", string wear = "I", bool damaged = false)
            => new Pin(id, model, wear, damaged);

        [Test]
        public void SortsOrdinallyWithoutChangingStockAndRepeats()
        {
            var stock = new[] { P("z"), P("a"), P("Z"), P("B"), P("A"), P("0", damaged: true) };
            var original = (Pin[])stock.Clone();
            for (int run = 0; run < 2; run++)
            {
                var trip = Prepare(stock, 2, Pallets | CargoFit.Feature.Refrigeration);
                Assert.That(trip.Status, Is.EqualTo(CargoFit.Verdict.Compatible));
                Assert.That(trip.Result.CanDeliver, Is.True);
                Assert.That(trip.Result.Groups.Count, Is.EqualTo(1));
                var group = trip.Result.Groups[0];
                Assert.That(group.Sets.Count, Is.EqualTo(2));
                Assert.That(group.Sets[0], Is.EqualTo(new[] { "A", "B" }));
                Assert.That(group.Sets[1], Is.EqualTo(new[] { "Z", "a" }));
                Assert.That(group.Remainder, Is.EqualTo(new[] { "z" }));
                Assert.That(stock, Is.EqualTo(original));
            }
        }

        [Test]
        public void KeepsTwoShortGroupsSeparateFromCompleteGroup()
        {
            var stock = new[] { P("b", "B"), P("a", wear: "II"), P("y"), P("x"),
                P("d", "B", damaged: true) };
            var groups = Prepare(stock, 2, Pallets).Result.Groups;
            Assert.That(groups.Count, Is.EqualTo(3));
            Assert.That(groups[0].Sets[0], Is.EqualTo(new[] { "x", "y" }));
            Assert.That(groups[0].Remainder, Is.Empty);
            Assert.That(groups[1].WearClass, Is.EqualTo("II"));
            Assert.That(groups[1].Remainder, Is.EqualTo(new[] { "a" }));
            Assert.That(groups[2].Model, Is.EqualTo("B"));
            Assert.That(groups[2].Remainder, Is.EqualTo(new[] { "b" }));
            Assert.That(groups[1].Sets, Is.Empty);
            Assert.That(groups[2].Sets, Is.Empty);
        }

        [TestCase(2)]
        [TestCase(int.MaxValue)]
        public void ShortageIsValid(int size)
        {
            var plan = Prepare(new[] { P("1"), P("2", "B") }, size, Pallets).Result;
            Assert.That(plan.CanDeliver, Is.False);
            Assert.That(plan.Groups.Count, Is.EqualTo(2));
        }

        [Test]
        public void HandlesEmptyAndSinglePinSets()
        {
            Assert.That(Prepare(Array.Empty<Pin>(), 1, Pallets).Result.CanDeliver, Is.False);
            Assert.That(Prepare(new[] { P("d", damaged: true) }, 1, Pallets).Result.Groups, Is.Empty);
            Assert.That(Prepare(new[] { P("x") }, 1, Pallets).Result.Groups[0].Sets[0],
                Is.EqualTo(new[] { "x" }));
        }

        [TestCase(null, CargoFit.Verdict.Unknown)]
        [TestCase(9, CargoFit.Verdict.Unknown)]
        [TestCase(0, CargoFit.Verdict.Incompatible)]
        [TestCase(2, CargoFit.Verdict.Incompatible)]
        public void StopsBeforePlanning(int? flags, CargoFit.Verdict expected)
        {
            var trip = Prepare(null, 0, (CargoFit.Feature?)flags);
            Assert.That(trip.Status, Is.EqualTo(expected));
            Assert.That(trip.Result, Is.Null);
        }

        [Test]
        public void RejectsMalformedStockAndInvalidSizes()
        {
            Assert.Throws<ArgumentNullException>(() => Prepare(null, 1, Pallets));
            Assert.Throws<ArgumentException>(() => Prepare(new[] { P(" ") }, 1, Pallets));
            Assert.Throws<ArgumentException>(() => Prepare(new[] { P("a", null) }, 1, Pallets));
            Assert.Throws<ArgumentException>(() => Prepare(new[] { P("a", wear: "") }, 1, Pallets));
            Assert.Throws<ArgumentException>(() => Prepare(new[] { P("a"), P("a", "B", damaged: true) }, 1, Pallets));
            Assert.Throws<ArgumentOutOfRangeException>(() => Prepare(Array.Empty<Pin>(), 0, Pallets));
            Assert.Throws<ArgumentOutOfRangeException>(() => Prepare(Array.Empty<Pin>(), -1, Pallets));
        }
    }
}
