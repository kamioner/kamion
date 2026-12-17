using System;
using Game.Gameplay;
using Feature = Game.Gameplay.CargoFit.Feature;
using Status = Game.Gameplay.BikeNightBalance.Status;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE
    public class B3015Tests
    {
        private const Feature Pallets = Feature.Pallets;
        private static readonly string[] Empty = Array.Empty<string>();
        private static readonly (string, long)[] NoScans = Array.Empty<(string, long)>();

        [Test]
        public void ExactBalance()
        {
            var result = BikeNightBalance.Check(Pallets, 1, new[] { "b", "A", "B", "A" },
                new[] { ("b", 1439L), ("A", 1440L), ("z", 1500L), ("A", 2879L),
                    ("Z", 1600L), ("z", 1700L), ("z", 1800L), ("B", 2880L) });
            Assert.That(result.State, Is.EqualTo(Status.Success));
            Assert.That(result.Missing, Is.EqualTo(new[] { "B", "b" }));
            Assert.That(result.Unplanned, Is.EqualTo(new[] { "Z", "z" }));
            Assert.That(result.Repeated, Is.EqualTo(new[] { "A", "z" }));
        }

        [Test]
        public void BeforeMidnight()
        {
            var result = BikeNightBalance.Check(Pallets, 0, new[] { "A" }, new[] { ("A", 1440L) });
            Assert.That(result.State, Is.EqualTo(Status.Success));
            Assert.That(result.Missing, Is.EqualTo(new[] { "A" }));
            Assert.That(result.Unplanned, Is.EqualTo(Empty));
            Assert.That(result.Repeated, Is.EqualTo(Empty));
        }

        [Test]
        public void AtMidnight()
        {
            var result = BikeNightBalance.Check(Pallets, 1, new[] { "A" }, new[] { ("A", 1440L) });
            Assert.That(result.State, Is.EqualTo(Status.Success));
            Assert.That(result.Missing, Is.EqualTo(Empty));
            Assert.That(result.Unplanned, Is.EqualTo(Empty));
            Assert.That(result.Repeated, Is.EqualTo(Empty));
        }

        [Test]
        public void UnknownDeclaration()
        {
            var result = BikeNightBalance.Check(null, -1, null, null);
            Assert.That(result.State, Is.EqualTo(Status.Unknown));
            Assert.That(result.Missing, Is.EqualTo(Empty));
            Assert.That(result.Unplanned, Is.EqualTo(Empty));
            Assert.That(result.Repeated, Is.EqualTo(Empty));
        }

        [Test]
        public void NoPallets()
        {
            var result = BikeNightBalance.Check(Feature.None, -1, null, null);
            Assert.That(result.State, Is.EqualTo(Status.Incompatible));
            Assert.That(result.Missing, Is.EqualTo(Empty));
            Assert.That(result.Unplanned, Is.EqualTo(Empty));
            Assert.That(result.Repeated, Is.EqualTo(Empty));
        }

        [Test]
        public void LastMinute()
        {
            var result = BikeNightBalance.Check(Pallets, long.MaxValue / 1440, new[] { "A" }, new[] { ("A", long.MaxValue) });
            Assert.That(result.State, Is.EqualTo(Status.Success));
            Assert.That(result.Missing, Is.EqualTo(Empty));
            Assert.That(result.Unplanned, Is.EqualTo(Empty));
            Assert.That(result.Repeated, Is.EqualTo(Empty));
        }

        [Test]
        public void OverflowDay()
        {
            var result = BikeNightBalance.Check(Pallets, long.MaxValue, Empty, NoScans);
            Assert.That(result.State, Is.EqualTo(Status.InvalidInput));
            Assert.That(result.Missing, Is.EqualTo(Empty));
            Assert.That(result.Unplanned, Is.EqualTo(Empty));
            Assert.That(result.Repeated, Is.EqualTo(Empty));
        }

        [Test]
        public void NegativeDay()
        {
            var result = BikeNightBalance.Check(Pallets, -1, Empty, NoScans);
            Assert.That(result.State, Is.EqualTo(Status.InvalidInput));
            Assert.That(result.Missing, Is.EqualTo(Empty));
            Assert.That(result.Unplanned, Is.EqualTo(Empty));
            Assert.That(result.Repeated, Is.EqualTo(Empty));
        }

        [Test]
        public void MissingPlan()
        {
            var result = BikeNightBalance.Check(Pallets, 0, null, NoScans);
            Assert.That(result.State, Is.EqualTo(Status.InvalidInput));
            Assert.That(result.Missing, Is.EqualTo(Empty));
            Assert.That(result.Unplanned, Is.EqualTo(Empty));
            Assert.That(result.Repeated, Is.EqualTo(Empty));
        }

        [Test]
        public void MissingScans()
        {
            var result = BikeNightBalance.Check(Pallets, 0, Empty, null);
            Assert.That(result.State, Is.EqualTo(Status.InvalidInput));
            Assert.That(result.Missing, Is.EqualTo(Empty));
            Assert.That(result.Unplanned, Is.EqualTo(Empty));
            Assert.That(result.Repeated, Is.EqualTo(Empty));
        }

        [Test]
        public void BlankPlanId()
        {
            var result = BikeNightBalance.Check(Pallets, 0, new[] { " " }, NoScans);
            Assert.That(result.State, Is.EqualTo(Status.InvalidInput));
            Assert.That(result.Missing, Is.EqualTo(Empty));
            Assert.That(result.Unplanned, Is.EqualTo(Empty));
            Assert.That(result.Repeated, Is.EqualTo(Empty));
        }

        [Test]
        public void BlankScanId()
        {
            var result = BikeNightBalance.Check(Pallets, 0, Empty, new[] { ("X", 0L), ("", 1L) });
            Assert.That(result.State, Is.EqualTo(Status.InvalidInput));
            Assert.That(result.Missing, Is.EqualTo(Empty));
            Assert.That(result.Unplanned, Is.EqualTo(Empty));
            Assert.That(result.Repeated, Is.EqualTo(Empty));
        }

        [Test]
        public void NegativeMinute()
        {
            var result = BikeNightBalance.Check(Pallets, 0, Empty, new[] { ("A", -1L) });
            Assert.That(result.State, Is.EqualTo(Status.InvalidInput));
            Assert.That(result.Missing, Is.EqualTo(Empty));
            Assert.That(result.Unplanned, Is.EqualTo(Empty));
            Assert.That(result.Repeated, Is.EqualTo(Empty));
        }
    }
}
