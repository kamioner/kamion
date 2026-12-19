using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.CragVanStops;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: fictional route, masses in grams.
    public class B9206Tests
    {
        const CargoFit.Feature Van = CargoFit.Feature.Pallets;
        static readonly Pallet[] Empty = Array.Empty<Pallet>();
        static readonly string[] None = Array.Empty<string>();

        [Test]
        public void DeliveryMakesRoomAtBothLimits()
        {
            var manifest = new[] { new Pallet("P", long.MaxValue) };
            var route = new[] { new Stop("H", new[] { "P" }, new[] { new Pallet("R", long.MaxValue) }) };
            var result = Evaluate(Van, long.MaxValue, 1, manifest, route);
            Assert.That(result.Fit, Is.EqualTo(CargoFit.Verdict.Compatible));
            Assert.That(result.Status, Is.EqualTo(Outcome.Feasible));
            Assert.That(result.FirstExcess, Is.Null);
        }

        [Test]
        public void DeparturePrecedesUnload()
        {
            var result = Evaluate(Van, 100, 1, new[] { new Pallet("P", 105, 2) },
                new[] { new Stop("H", new[] { "P" }, Empty) });
            Assert.That(result.Status, Is.EqualTo(Outcome.OverCapacity));
            var stage = result.FirstExcess.Value;
            Assert.That(stage.Number, Is.Zero);
            Assert.That(stage.StopId, Is.Null);
            Assert.That(stage.ExcessGrams, Is.EqualTo(5));
            Assert.That(stage.ExcessSlots, Is.EqualTo(1));
        }

        [Test]
        public void FirstWholePickupWinsInRouteOrder()
        {
            var manifest = new[] { new Pallet("p", 50), new Pallet("P", 40) };
            var ids = new[] { "P" };
            var returns = new[] { new Pallet("r2", 60), new Pallet("r1", 30, 2) };
            var route = new[] {
                new Stop("Z", ids, returns),
                new Stop("A", new[] { "p" }, new[] { new Pallet("r3", 200) })
            };
            var result = Evaluate(Van, 100, 2, manifest, route);
            var stage = result.FirstExcess.Value;
            Assert.That(stage.Number, Is.EqualTo(1));
            Assert.That(stage.StopId, Is.EqualTo("Z"));
            Assert.That(stage.Grams, Is.EqualTo(140));
            Assert.That(stage.Slots, Is.EqualTo(4));
            Assert.That(stage.ExcessGrams, Is.EqualTo(40));
            Assert.That(stage.ExcessSlots, Is.EqualTo(2));
            Assert.That(Evaluate(Van, 100, 2, manifest, route), Is.EqualTo(result));
            Assert.That(route[0].Id, Is.EqualTo("Z"));
            Assert.That(manifest[0].Id, Is.EqualTo("p"));
            Assert.That(ids[0], Is.EqualTo("P"));
            Assert.That(returns[0].Id, Is.EqualTo("r2"));
        }

        [Test]
        public void ReturnsStayOnBoard()
        {
            var route = new[] {
                new Stop("Z", None, new[] { new Pallet("x", 50) }),
                new Stop("A", None, new[] { new Pallet("y", 51) })
            };
            var mass = Evaluate(Van, 100, 2, Empty, route).FirstExcess.Value;
            Assert.That(mass.Number, Is.EqualTo(2));
            Assert.That(mass.ExcessGrams, Is.EqualTo(1));
            Assert.That(mass.ExcessSlots, Is.Zero);
            var slots = Evaluate(Van, 101, 1, Empty, route).FirstExcess.Value;
            Assert.That(slots.ExcessGrams, Is.Zero);
            Assert.That(slots.ExcessSlots, Is.EqualTo(1));
        }

        [Test]
        public void GatePrecedesValidation()
        {
            var unknown = Evaluate(null, 0, 0, null, null);
            Assert.That(unknown.Fit, Is.EqualTo(CargoFit.Verdict.Unknown));
            Assert.That(unknown.Status, Is.EqualTo(Outcome.NoPlan));
            Assert.That(unknown.FirstExcess, Is.Null);
            var rejected = Evaluate(CargoFit.Feature.None, 1, 1, Empty, Array.Empty<Stop>());
            Assert.That(rejected.Fit, Is.EqualTo(CargoFit.Verdict.Incompatible));
            Assert.That(rejected.Status, Is.EqualTo(Outcome.NoPlan));
            Assert.That(rejected.FirstExcess, Is.Null);
        }

        [Test]
        public void InvalidDefinitionsAndRanges()
        {
            var stops = Array.Empty<Stop>();
            var p = new Pallet("p", 1);
            Assert.That(Evaluate(Van, 0, 1, Empty, stops).Status, Is.EqualTo(Outcome.InvalidData));
            Assert.That(Evaluate(Van, 1, -1, Empty, stops).Status, Is.EqualTo(Outcome.InvalidData));
            Assert.That(Evaluate(Van, 1, 1, null, stops).Status, Is.EqualTo(Outcome.InvalidData));
            Assert.That(Evaluate(Van, 1, 1, new[] { p, p }, stops).Status, Is.EqualTo(Outcome.InvalidData));
            Assert.That(Evaluate(Van, 1, 1, new[] { new Pallet(" ", 1) }, stops).Status, Is.EqualTo(Outcome.InvalidData));
            Assert.That(Evaluate(Van, 1, 1, new[] { new Pallet("x", 0) }, stops).Status, Is.EqualTo(Outcome.InvalidData));
            Assert.That(Evaluate(Van, 1, 1, new[] { new Pallet("x", 1, 0) }, stops).Status, Is.EqualTo(Outcome.InvalidData));
        }

        [Test]
        public void InvalidTailOverridesDepartureExcess()
        {
            var manifest = new[] { new Pallet("P", long.MaxValue) };
            var delivery = new Stop("H", new[] { "P" }, Empty);
            Outcome Check(params Stop[] stops) => Evaluate(Van, 1, 1, manifest, stops).Status;
            Assert.That(Check(new Stop("H", None, new[] { new Pallet("R", 1) })), Is.EqualTo(Outcome.InvalidData));
            Assert.That(Check(delivery, new Stop("H", None, Empty)), Is.EqualTo(Outcome.InvalidData));
            Assert.That(Check(delivery, new Stop("B", None, manifest)), Is.EqualTo(Outcome.InvalidData));
            Assert.That(Check(delivery, new Stop("B", new[] { "P" }, Empty)), Is.EqualTo(Outcome.InvalidData));
            Assert.That(Check(new Stop("H", new[] { "p" }, Empty)), Is.EqualTo(Outcome.InvalidData));
            Assert.That(Check(new Stop(" ", None, Empty)), Is.EqualTo(Outcome.InvalidData));
            Assert.That(Check(new Stop("H", null, Empty)), Is.EqualTo(Outcome.InvalidData));
        }
    }
}
