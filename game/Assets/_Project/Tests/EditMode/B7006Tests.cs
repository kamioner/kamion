using System;
using System.Linq;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.DetourDeck;
using Feature = Game.Gameplay.CargoFit.Feature;
using Verdict = Game.Gameplay.CargoFit.Verdict;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic route and dimensions in mm.
    public class B7006Tests
    {
        [Test]
        public void ReverseRouteStableGroupsAndRepeatableInput()
        {
            var stops = new[] { "B", "unused", "A", "a" };
            var racks = new[] {
                new Rack("b", "B", 100), new Rack("z", "a", 200),
                new Rack("m", "A", 300), new Rack("a", "a", 400)
            };
            var original = racks.ToArray();
            for (int i = 0; i < 2; i++)
            {
                var result = PlanLoading(Feature.Pallets | Feature.Refrigeration, stops, racks, 1030, 10);
                Assert.That(result.Verdict, Is.EqualTo(Verdict.Compatible));
                Assert.That(result.Plan.Fits, Is.True);
                Assert.That(result.Plan.RequiredMm, Is.EqualTo(1030));
                Assert.That(result.Plan.ShortfallMm, Is.Zero);
                Assert.That(result.Plan.LoadingOrder.Select(r => r.Id), Is.EqualTo(new[] { "z", "a", "m", "b" }));
                Assert.That(stops, Is.EqualTo(new[] { "B", "unused", "A", "a" }));
                Assert.That(racks, Is.EqualTo(original));
            }
        }

        [Test]
        public void OneMillimetreShort()
        {
            var racks = new[] { new Rack("1", "A", 100), new Rack("2", "A", 200) };
            var result = PlanLoading(Feature.Pallets, new[] { "A" }, racks, 309, 10);
            Assert.That(result.Verdict, Is.EqualTo(Verdict.Compatible));
            Assert.That(result.Plan.RequiredMm, Is.EqualTo(310));
            Assert.That(result.Plan.ShortfallMm, Is.EqualTo(1));
            Assert.That(result.Plan.Fits, Is.False);
            Assert.That(result.Plan.LoadingOrder, Is.Empty);
        }

        [Test]
        public void EmptyAndSingleRackHaveNoGap()
        {
            var stops = new[] { "A" };
            var empty = PlanLoading(Feature.Pallets, stops, Array.Empty<Rack>(), 1, int.MaxValue).Plan;
            Assert.That(empty.RequiredMm, Is.Zero);
            Assert.That(empty.LoadingOrder, Is.Empty);
            var one = PlanLoading(Feature.Pallets, stops, new[] { new Rack("r", "A", 1) }, 1, int.MaxValue).Plan;
            Assert.That(one.RequiredMm, Is.EqualTo(1));
            Assert.That(one.LoadingOrder.Count, Is.EqualTo(1));
        }

        [Test]
        public void WideSumIncludesGap()
        {
            var racks = new[] { new Rack("1", "A", int.MaxValue), new Rack("2", "A", int.MaxValue) };
            var plan = PlanLoading(Feature.Pallets, new[] { "A" }, racks, int.MaxValue, int.MaxValue).Plan;
            Assert.That(plan.RequiredMm, Is.EqualTo(3L * int.MaxValue));
            Assert.That(plan.ShortfallMm, Is.EqualTo(2L * int.MaxValue));
        }

        [TestCase(null, Verdict.Unknown)]
        [TestCase((Feature)9, Verdict.Unknown)]
        [TestCase(Feature.None, Verdict.Incompatible)]
        [TestCase(Feature.LooseBulk, Verdict.Incompatible)]
        public void GatePrecedesPlanning(Feature? declared, Verdict expected)
        {
            var result = PlanLoading(declared, null, null, 0, -1);
            Assert.That(result.Verdict, Is.EqualTo(expected));
            Assert.That(result.Plan, Is.Null);
        }

        [Test]
        public void InvalidManifestEvenWhenTooLong()
        {
            var stops = new[] { "A", "B" };
            var first = new Rack("r", "A", 2);
            void Reject(Rack other) => Assert.Throws<ArgumentException>(() =>
                PlanLoading(Feature.Pallets, stops, new[] { first, other }, 1, 0));
            Reject(new Rack("s", "a", 1));
            Reject(new Rack("s", null, 1));
            Reject(new Rack("r", "B", 1));
            Reject(new Rack(" ", "A", 1));
            Assert.Throws<ArgumentException>(() => PlanLoading(Feature.Pallets, new[] { "A", "A" }, new[] { first }, 2, 0));
            Assert.Throws<ArgumentException>(() => PlanLoading(Feature.Pallets, new[] { " " }, new[] { first }, 2, 0));
            Assert.Throws<ArgumentNullException>(() => PlanLoading(Feature.Pallets, null, new[] { first }, 2, 0));
            Assert.Throws<ArgumentNullException>(() => PlanLoading(Feature.Pallets, stops, null, 2, 0));
        }

        [TestCase(0, 0, 1)]
        [TestCase(1, -1, 1)]
        [TestCase(1, 0, 0)]
        [TestCase(1, 0, -1)]
        public void InvalidDimensions(int deck, int gap, int length)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => PlanLoading(Feature.Pallets,
                new[] { "A" }, new[] { new Rack("r", "A", length) }, deck, gap));
        }
    }
}
