using System;
using Game.Gameplay;
using NUnit.Framework;
using Model = Game.Gameplay.PuppetLampCustody;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: fictional lamp IDs, locations and simulation minutes.
    public class B11013Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        private readonly string[] places = { "auto", "A", "B", "mag" };
        private readonly (string, string)[] start = { ("z", "mag"), ("Z", "auto") };
        private readonly (long, string, string, string)[] moves =
        {
            (long.MaxValue, "Z", "A", "mag"),
            (1441, "Z", "auto", "B"),
            (1441, "Z", "B", "A"),
            (0, "z", "mag", "auto")
        };

        [Test]
        public void ReplayInTimeThenInputOrder()
        {
            var (fit, result) = Model.Replay(Pallets, places, start, moves);
            Assert.That(fit, Is.EqualTo(CargoFit.Verdict.Compatible));
            Assert.That(result.Status, Is.EqualTo(Model.Outcome.Completed));
            Assert.That(result.ErrorIndex, Is.Null);
            Assert.That(result.Locations.Keys, Is.EqualTo(new[] { "Z", "z" }));
            Assert.That(result.Locations.Values, Is.EqualTo(new[] { "mag", "auto" }));
        }

        [Test]
        public void StageNeverHeldLamp()
        {
            var result = Model.Replay(Pallets, places, start, new[]
            {
                (8L, "Z", "A", "mag"),
                (6L, "Z", "auto", "B"),
                (6L, "Z", "A", "auto"),
                (7L, "z", "mag", "B")
            }).Result;
            Assert.That(result.Status, Is.EqualTo(Model.Outcome.SenderMismatch));
            Assert.That(result.ErrorIndex, Is.EqualTo(2));
            Assert.That(result.Locations["Z"], Is.EqualTo("B"));
            Assert.That(result.Locations["z"], Is.EqualTo("mag"));
        }

        [Test]
        public void InvalidSetup()
        {
            Assert.That(Model.Replay(Pallets, null, start, moves).Result.Status, Is.EqualTo(Model.Outcome.InvalidData));
            Assert.That(Model.Replay(Pallets, new[] { "A", "A" }, start, moves).Result.Status, Is.EqualTo(Model.Outcome.InvalidData));
            Assert.That(Model.Replay(Pallets, places, new[] { ("Z", "A"), ("Z", "B") }, moves).Result.Status,
                Is.EqualTo(Model.Outcome.InvalidData));
            Assert.That(Model.Replay(Pallets, places, new[] { (" ", "A") }, moves).Result.Status,
                Is.EqualTo(Model.Outcome.InvalidData));
            Assert.That(Model.Replay(Pallets, places, new[] { ("Z", "X") }, moves).Result.Status,
                Is.EqualTo(Model.Outcome.InvalidData));
        }

        [Test]
        public void InvalidTransfers()
        {
            foreach (var move in new[]
            {
                (long.MinValue, "Z", "auto", "A"), (0L, "x", "auto", "A"),
                (0L, "Z", "X", "A"), (0L, "Z", "auto", "X"), (0L, "Z", "auto", "auto")
            })
            {
                var result = Model.Replay(Pallets, places, start, new[] { move }).Result;
                Assert.That(result.Status, Is.EqualTo(Model.Outcome.InvalidData));
                Assert.That(result.ErrorIndex, Is.EqualTo(0));
                Assert.That(result.Locations, Is.Null);
            }
        }

        [Test]
        public void GatePrecedesValidation()
        {
            var unknown = Model.Replay(null, null, null, null);
            var incompatible = Model.Replay(CargoFit.Feature.None, places, start, moves);
            Assert.That(unknown.Verdict, Is.EqualTo(CargoFit.Verdict.Unknown));
            Assert.That(unknown.Result, Is.Null);
            Assert.That(incompatible.Verdict, Is.EqualTo(CargoFit.Verdict.Incompatible));
            Assert.That(incompatible.Result, Is.Null);
        }

        [Test]
        public void RepeatWithoutChangingInputs()
        {
            var before = moves.Clone();
            var first = Model.Replay(Pallets, places, start, moves).Result;
            var second = Model.Replay(Pallets, places, start, moves).Result;
            Assert.That(second.Status, Is.EqualTo(first.Status));
            Assert.That(second.Locations, Is.EqualTo(first.Locations));
            Assert.That(moves, Is.EqualTo(before));
            Assert.That(start, Is.EqualTo(new[] { ("z", "mag"), ("Z", "auto") }));
            Assert.That(places, Is.EqualTo(new[] { "auto", "A", "B", "mag" }));
        }
    }
}
