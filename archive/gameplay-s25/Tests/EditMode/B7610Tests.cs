using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.PuzzleDepotDisplays;

namespace Game.Tests.EditMode
{
    public class B7610Tests
    {
        // WORKING_VALUE: all IDs, quantities and slot counts below.
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        static readonly string[] None = Array.Empty<string>();
        static readonly Stand[] Stands = {
            new Stand("b", "E"), new Stand("A", "E"),
            new Stand("r", "F", "Z"), new Stand("R", "F", "Z")
        };

        [Test]
        public void FullTruckExchangesAndRevisitsStore()
        {
            var stock = new[] { ("E", 2), ("F", int.MaxValue) };
            var stops = new[] {
                new Stop("Z", new[] { "b" }, new[] { "r" }),
                new Stop("Z", new[] { "A" }, new[] { "R" }),
                new Stop("A", None, None)
            };
            var trip = Run(Pallets, 2, Stands, stock, stops);
            Assert.That(trip.Verdict, Is.EqualTo(CargoFit.Verdict.Compatible));
            Assert.That(trip.Result.Status, Is.EqualTo(Outcome.Complete));
            var loads = trip.Result.AfterStops;
            Assert.That(loads.Count, Is.EqualTo(3));
            Assert.That(loads[0].NewStands, Is.EqualTo(new[] { "A" }));
            Assert.That(loads[0].Returns, Is.EqualTo(new[] { "r" }));
            Assert.That(loads[0].Demos["E"], Is.EqualTo(1));
            Assert.That(loads[1].NewStands, Is.Empty);
            Assert.That(loads[1].Returns, Is.EqualTo(new[] { "R", "r" }));
            Assert.That(loads[1].Demos["E"], Is.Zero);
            Assert.That(loads[2].Store, Is.EqualTo("A"));
            Assert.That(loads[2].Demos["F"], Is.EqualTo(int.MaxValue));
            Assert.That(stock[0].Item2, Is.EqualTo(2));
            Assert.That(Stands[0].Store, Is.Null);
        }

        [Test]
        public void EachStandNeedsItsOwnCopy()
        {
            var stop = new Stop("Z", new[] { "A", "b" }, None);
            var result = Run(Pallets, 2, Stands, new[] { ("E", 1), ("F", 1) }, new[] { stop }).Result;
            Assert.That(result.Status, Is.EqualTo(Outcome.MissingDemo));
            Assert.That(result.AfterStops, Is.Empty);
        }

        [Test]
        public void WrongEditionStopsRouteBeforeExchange()
        {
            var stops = new[] {
                new Stop("Z", new[] { "A" }, None),
                new Stop("Z", new[] { "b" }, new[] { "R" }),
                new Stop("Z", None, new[] { "r" })
            };
            var result = Run(Pallets, 2, Stands, new[] { ("E", 1), ("e", 1) }, stops).Result;
            Assert.That(result.Status, Is.EqualTo(Outcome.MissingDemo));
            Assert.That(result.AfterStops.Count, Is.EqualTo(1));
            Assert.That(result.AfterStops[0].Returns, Is.Empty);
            Assert.That(result.AfterStops[0].NewStands, Is.EqualTo(new[] { "b" }));
            Assert.That(result.AfterStops[0].Demos["e"], Is.EqualTo(1));
        }

        [Test]
        public void ReturnsNeedFreeSlots()
        {
            var stop = new Stop("Z", new[] { "A" }, new[] { "R", "r" });
            var result = Run(Pallets, 2, Stands, new[] { ("E", 1) }, new[] { stop }).Result;
            Assert.That(result.Status, Is.EqualTo(Outcome.NoSpace));
            Assert.That(result.AfterStops, Is.Empty);
        }

        [Test]
        public void ReturnMustBeOnThatFloorOnlyOnce()
        {
            var pickup = new Stop("Z", None, new[] { "r" });
            var wrong = new Stop("z", None, new[] { "r" });
            var stock = new[] { ("F", 1) };
            Assert.That(Run(Pallets, 4, Stands, stock, new[] { wrong }).Result.Status, Is.EqualTo(Outcome.MissingReturn));
            var repeat = Run(Pallets, 4, Stands, stock, new[] { pickup, pickup }).Result;
            Assert.That(repeat.Status, Is.EqualTo(Outcome.MissingReturn));
            Assert.That(repeat.AfterStops.Count, Is.EqualTo(1));
            var reuse = new Stop("Z", new[] { "r" }, None);
            Assert.That(Run(Pallets, 4, Stands, stock, new[] { pickup, reuse }).Result.Status, Is.EqualTo(Outcome.MissingStand));
        }

        [Test]
        public void InvalidDefinitionsAndRanges()
        {
            var stops = Array.Empty<Stop>();
            var stock = new[] { ("E", 1) };
            Assert.That(() => Run(Pallets, 1, Stands, stock, stops), Throws.ArgumentException);
            Assert.That(() => Run(Pallets, 2, new[] { Stands[0], Stands[0] }, stock, stops), Throws.ArgumentException);
            Assert.That(() => Run(Pallets, 2, Stands, new[] { ("E", 0), ("E", 1) }, stops), Throws.ArgumentException);
            Assert.That(() => Run(Pallets, 2, Stands, new[] { ("E", -1) }, stops), Throws.ArgumentException);
            Assert.That(() => Run(Pallets, 2, Stands, stock, new[] { new Stop(" ", None, None) }), Throws.ArgumentException);
            Assert.That(() => Run(Pallets, 2, Stands, stock, new[] { new Stop("Z", None, new[] { "?" }) }), Throws.ArgumentException);
            Assert.That(() => Run(Pallets, 2, Stands, stock, new[] { new Stop("Z", new[] { "A", "A" }, None) }), Throws.ArgumentException);
        }

        [Test]
        public void GatePrecedesOperation()
        {
            var unknown = Run(null, 0, null, null, null);
            Assert.That(unknown.Verdict, Is.EqualTo(CargoFit.Verdict.Unknown));
            Assert.That(unknown.Result, Is.Null);
            var denied = Run(CargoFit.Feature.None, 0, null, null, null);
            Assert.That(denied.Verdict, Is.EqualTo(CargoFit.Verdict.Incompatible));
            Assert.That(denied.Result, Is.Null);
        }
    }
}
