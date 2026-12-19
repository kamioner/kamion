using System;
using System.Linq;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.CragDryPickup;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: fictional drying contract, absolute minutes.
    public class B9211Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void PickupIncludesArrivalAndUsesOrdinalTies()
        {
            var batches = new[] { ("a", 9L, 3L), ("Z", 8L, 4L), ("B", 8L, 1L), ("C", 12L, 1L) };
            var result = Plan(Pallets, 12, batches, Array.Empty<(long, long)>());
            Assert.That(result.Fit == CargoFit.Verdict.Compatible);
            Assert.That(result.Status == Outcome.Ready);
            Assert.That(result.Pickup.SequenceEqual(new[] { "B", "Z", "a" }));
            Assert.That(result.Schedule.SequenceEqual(new[] { ("B", 9L), ("Z", 12L), ("a", 12L), ("C", 13L) }));
        }

        [Test]
        public void WashEndsInsideTwoOutages()
        {
            var stops = new[] { (12L, 20L), (5L, 16L), (14L, 15L), (20L, 22L), (25L, 30L) };
            var batches = new[] { ("A", 13L, 3L), ("B", 3L, 6L) };
            var first = Plan(Pallets, 25, batches, stops);
            var again = Plan(Pallets, 25, batches, stops);
            Assert.That(first.Schedule.SequenceEqual(new[] { ("A", 25L), ("B", 31L) }));
            Assert.That(first.Pickup.SequenceEqual(new[] { "A" }));
            Assert.That(first.Schedule.SequenceEqual(again.Schedule));
            Assert.That(first.Pickup.SequenceEqual(again.Pickup));
            Assert.That(stops.SequenceEqual(new[] { (12L, 20L), (5L, 16L), (14L, 15L), (20L, 22L), (25L, 30L) }));
            Assert.That(batches.SequenceEqual(new[] { ("A", 13L, 3L), ("B", 3L, 6L) }));
        }

        [Test]
        public void TooEarlyAcrossMidnight()
        {
            var result = Plan(Pallets, 1441, new[] { ("A", 1439L, 2L) }, new[] { (1440L, 1441L) });
            Assert.That(result.Status == Outcome.Infeasible);
            Assert.That(result.Pickup.Count == 0);
            Assert.That(result.Schedule.Single().ReadyAt == 1442);
        }

        [Test]
        public void CargoGatePrecedesValidation()
        {
            var unknown = Plan(null, -1, null, null);
            var incompatible = Plan(CargoFit.Feature.None, -1, null, null);
            Assert.That(unknown.Fit == CargoFit.Verdict.Unknown);
            Assert.That(incompatible.Fit == CargoFit.Verdict.Incompatible);
            Assert.That(unknown.Status == Outcome.Blocked && unknown.Schedule == null && unknown.Pickup == null);
            Assert.That(incompatible.Status == Outcome.Blocked && incompatible.Schedule == null && incompatible.Pickup == null);
        }

        [Test]
        public void InvalidInputAndOverflowDiscardPartialResults()
        {
            var ok = new[] { ("A", 1L, 1L) };
            var none = Array.Empty<(long, long)>();
            Assert.That(Plan(Pallets, -1, ok, none).Status == Outcome.InvalidData);
            Assert.That(Plan(Pallets, 1, null, none).Status == Outcome.InvalidData);
            Assert.That(Plan(Pallets, 1, ok, null).Status == Outcome.InvalidData);
            Assert.That(Plan(Pallets, 1, ok, new[] { (2L, 2L) }).Status == Outcome.InvalidData);
            Assert.That(Plan(Pallets, 1, new[] { ok[0], ok[0] }, none).Status == Outcome.InvalidData);
            Assert.That(Plan(Pallets, 1, new[] { (" ", 0L, 1L) }, none).Status == Outcome.InvalidData);
            Assert.That(Plan(Pallets, 1, new[] { ("A", 0L, 0L) }, none).Status == Outcome.InvalidData);
            var overflow = Plan(Pallets, 2, new[] { ok[0], ("B", 2L, 1L) }, new[] { (2L, long.MaxValue) });
            Assert.That(overflow.Status == Outcome.InvalidData);
            Assert.That(overflow.Schedule == null && overflow.Pickup == null);
        }
    }
}
