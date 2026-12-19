using System;
using System.Collections.Generic;
using Game.Gameplay;
using NUnit.Framework;
using Hall = Game.Gameplay.EventHireHall.Hall;
using Item = Game.Gameplay.EventHireHall.Item;

namespace Game.Tests.EditMode
{
    // B-9102 fictional event-hire scenario (WORKING_VALUE). Counts in pieces,
    // areas in cm^2. 12 tables of 12000 cm^2 + 60 chairs of 3600 cm^2 = 360000 cm^2.
    public sealed class B9102Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        private const long Required = 12L * 12000 + 60L * 3600; // 360000

        private static Item[] SampleItems() => new[]
        {
            new Item(12, 12000),  // stoly
            new Item(60, 3600)    // krzesla
        };

        private static Hall[] SampleHalls() => new[]
        {
            new Hall("duza", 900000, 200000),    // avail 700000, unused 340000
            new Hall("srednia", 480000, 100000), // avail 380000, unused 20000
            new Hall("ciasna", 400000, 50000)     // avail 350000 < required, excluded
        };

        [Test]
        public void TypicalSelectsHallWithSmallestUnusedArea()
        {
            var result = EventHireHall.Choose(Pallets, SampleItems(), SampleHalls());
            Assert.AreEqual(EventHireHall.Status.Selected, result.Status);
            Assert.IsTrue(result.Selected.HasValue);
            Assert.AreEqual("srednia", result.Selected.Value.HallId);
            Assert.AreEqual(Required, result.Selected.Value.RequiredCm2);
            Assert.AreEqual(380000L, result.Selected.Value.AvailableCm2);
            Assert.AreEqual(20000L, result.Selected.Value.UnusedCm2);
        }

        [Test]
        public void BoundaryEqualAvailableAndRequiredFits()
        {
            var halls = new[]
            {
                new Hall("zapas", 400000, 0), // unused 40000
                new Hall("rowna", 360000, 0) // avail == required, unused 0
            };
            var result = EventHireHall.Choose(Pallets, SampleItems(), halls);
            Assert.AreEqual(EventHireHall.Status.Selected, result.Status);
            Assert.AreEqual("rowna", result.Selected.Value.HallId);
            Assert.AreEqual(Required, result.Selected.Value.AvailableCm2);
            Assert.AreEqual(0L, result.Selected.Value.UnusedCm2);

            // One cm^2 short is not enough.
            var shortHalls = new[] { new Hall("krotka", Required - 1, 0) };
            var none = EventHireHall.Choose(Pallets, SampleItems(), shortHalls);
            Assert.AreEqual(EventHireHall.Status.NoSolution, none.Status);
            Assert.IsNull(none.Selected);
        }

        [Test]
        public void GateReturnsAllThreeVerdictsWithoutResult()
        {
            var unknown = EventHireHall.Choose(null, SampleItems(), SampleHalls());
            Assert.AreEqual(EventHireHall.Status.Unknown, unknown.Status);
            Assert.IsNull(unknown.Selected);

            var incompatible = EventHireHall.Choose(CargoFit.Feature.None, SampleItems(), SampleHalls());
            Assert.AreEqual(EventHireHall.Status.Incompatible, incompatible.Status);
            Assert.IsNull(incompatible.Selected);

            var superset = EventHireHall.Choose(
                Pallets | CargoFit.Feature.Refrigeration, SampleItems(), SampleHalls());
            Assert.AreEqual(EventHireHall.Status.Selected, superset.Status);
            Assert.AreEqual("srednia", superset.Selected.Value.HallId);

            // The gate precedes validation: bad data is not reported under a failed gate.
            var gated = EventHireHall.Choose(null, null, null);
            Assert.AreEqual(EventHireHall.Status.Unknown, gated.Status);
        }

        [Test]
        public void InvalidDataIsDistinguishedFromNoSolution()
        {
            var items = SampleItems();
            var halls = SampleHalls();
            Assert.AreEqual(EventHireHall.Status.InvalidData,
                EventHireHall.Choose(Pallets, null, halls).Status);
            Assert.AreEqual(EventHireHall.Status.InvalidData,
                EventHireHall.Choose(Pallets, items, null).Status);
            Assert.AreEqual(EventHireHall.Status.InvalidData,
                EventHireHall.Choose(Pallets, Array.Empty<Item>(), halls).Status);
            Assert.AreEqual(EventHireHall.Status.InvalidData,
                EventHireHall.Choose(Pallets, new[] { new Item(-1, 12000) }, halls).Status);
            Assert.AreEqual(EventHireHall.Status.InvalidData,
                EventHireHall.Choose(Pallets, new[] { new Item(2, 0) }, halls).Status);
            Assert.AreEqual(EventHireHall.Status.InvalidData,
                EventHireHall.Choose(Pallets, items, new[] { new Hall("", 500000, 0) }).Status);
            Assert.AreEqual(EventHireHall.Status.InvalidData,
                EventHireHall.Choose(Pallets, items, new[]
                {
                    new Hall("x", 500000, 0), new Hall("x", 400000, 0)
                }).Status);
            Assert.AreEqual(EventHireHall.Status.InvalidData,
                EventHireHall.Choose(Pallets, items, new[] { new Hall("x", 0, 0) }).Status);
            Assert.AreEqual(EventHireHall.Status.InvalidData,
                EventHireHall.Choose(Pallets, items, new[] { new Hall("x", 500000, -1) }).Status);
            Assert.AreEqual(EventHireHall.Status.InvalidData,
                EventHireHall.Choose(Pallets, items, new[] { new Hall("x", 400000, 500000) }).Status);
            // Overflow of count * area and of the running sum is bad data, not a crash.
            Assert.AreEqual(EventHireHall.Status.InvalidData,
                EventHireHall.Choose(Pallets, new[] { new Item(int.MaxValue, long.MaxValue) }, halls).Status);
            Assert.AreEqual(EventHireHall.Status.InvalidData,
                EventHireHall.Choose(Pallets, new[] { new Item(1, long.MaxValue), new Item(1, 1) }, halls).Status);

            var noFit = EventHireHall.Choose(Pallets, items, new[] { new Hall("mala", 100000, 0) });
            Assert.AreEqual(EventHireHall.Status.NoSolution, noFit.Status);
            Assert.IsNull(noFit.Selected);
        }

        [Test]
        public void DeterministicAndTieBrokenByOrdinalId()
        {
            var tie = new[]
            {
                new Hall("b", 380000, 0), // unused 20000
                new Hall("a", 380000, 0)  // unused 20000, ordinal-smaller ID wins
            };
            var first = EventHireHall.Choose(Pallets, SampleItems(), tie);
            var second = EventHireHall.Choose(Pallets, SampleItems(), tie);
            Assert.AreEqual(EventHireHall.Status.Selected, first.Status);
            Assert.AreEqual("a", first.Selected.Value.HallId);
            Assert.AreEqual(first.Selected, second.Selected);

            var reversed = new[] { tie[1], tie[0] };
            var other = EventHireHall.Choose(Pallets, SampleItems(), reversed);
            Assert.AreEqual("a", other.Selected.Value.HallId);
        }

        [Test]
        public void InputIsNotMutated()
        {
            var items = SampleItems();
            var halls = SampleHalls();
            var itemsBefore = new List<(int, long)>(items.Length);
            foreach (var i in items) itemsBefore.Add((i.Count, i.AreaCm2));
            var hallsBefore = new List<(string, long, long)>(halls.Length);
            foreach (var h in halls) hallsBefore.Add((h.Id, h.AreaCm2, h.ServiceAreaCm2));

            var result = EventHireHall.Choose(Pallets, items, halls);
            Assert.AreEqual(EventHireHall.Status.Selected, result.Status);

            Assert.AreEqual(itemsBefore.Count, items.Length);
            for (int i = 0; i < items.Length; i++)
                Assert.AreEqual(itemsBefore[i], (items[i].Count, items[i].AreaCm2));
            Assert.AreEqual(hallsBefore.Count, halls.Length);
            for (int i = 0; i < halls.Length; i++)
                Assert.AreEqual(hallsBefore[i],
                    (halls[i].Id, halls[i].AreaCm2, halls[i].ServiceAreaCm2));
        }
    }
}
