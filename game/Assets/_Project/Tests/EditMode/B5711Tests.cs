using System;
using Game.Gameplay;
using NUnit.Framework;
using H = Game.Gameplay.LaneScanHandover;
using F = Game.Gameplay.CargoFit.Feature;

namespace Game.Tests
{
    // WORKING_VALUE: fictional venues, lane numbers and serials.
    public sealed class B5711Tests
    {
        static H.Item[] Manifest() => new[]
        {
            new H.Item("K", 1, "Z"), new H.Item("K", 2, "W"),
            new H.Item("K", 1, "A"), new H.Item("L", 1, "B")
        };

        [Test]
        public void OnlyTheMissingSerialCompletesDelivery()
        {
            var items = Manifest();
            var scans = new[] { "A", "A", "W", "B", "X", "W", "X", "A" };
            var before = H.Check(F.Pallets, "K", 1, items, scans);
            Assert.That(before.Status, Is.EqualTo(CargoFit.Verdict.Compatible));
            Assert.That(before.Result.Accepted, Is.EqualTo(new[] { "A" }));
            Assert.That(before.Result.Missing, Is.EqualTo(new[] { "Z" }));
            Assert.That(before.Result.WrongLane, Is.EqualTo(new[] { "W" }));
            Assert.That(before.Result.Foreign, Is.EqualTo(new[] { "B", "X" }));
            Assert.That(before.Result.Repeated, Is.EqualTo(new[] { "A", "W", "X", "A" }));
            Assert.That(before.Result.Complete, Is.False);

            var corrected = new System.Collections.Generic.List<string>(scans) { "Z" };
            var after = H.Check(F.Pallets, "K", 1, items, corrected).Result;
            Assert.That(after.Complete, Is.True);
            Assert.That(after.Missing, Is.Empty);
            Assert.That(after.Accepted, Is.EqualTo(new[] { "A", "Z" }));
            Assert.That(before.Result.Complete, Is.False);
        }

        [Test]
        public void EmptyScansPreserveManifestOrder()
        {
            var result = H.Check(F.Pallets, "K", 1, Manifest(), Array.Empty<string>()).Result;
            Assert.That(result.Missing, Is.EqualTo(new[] { "Z", "A" }));
            Assert.That(result.Complete, Is.False);
        }

        [Test]
        public void OrdinalIdsAndMaximumLaneAreRepeatable()
        {
            var items = new[] { new H.Item("K", int.MaxValue, "x"), new H.Item("k", int.MaxValue, "X") };
            var original = (H.Item[])items.Clone();
            var scans = new[] { "X", "x" };
            for (int i = 0; i < 2; i++)
            {
                var r = H.Check(F.Pallets | F.Refrigeration, "K", int.MaxValue, items, scans).Result;
                Assert.That(r.Complete, Is.True);
                Assert.That(r.Accepted, Is.EqualTo(new[] { "x" }));
                Assert.That(r.Foreign, Is.EqualTo(new[] { "X" }));
            }
            Assert.That(items, Is.EqualTo(original));
            Assert.That(scans, Is.EqualTo(new[] { "X", "x" }));
        }

        [Test]
        public void CargoFitStopsBeforeValidation()
        {
            var unknown = H.Check(null, null, 0, null, null);
            Assert.That(unknown.Status, Is.EqualTo(CargoFit.Verdict.Unknown));
            Assert.That(unknown.Result, Is.Null);
            var flags = H.Check((F)int.MaxValue, "K", 1, Manifest(), new[] { "Z", "A" });
            Assert.That(flags.Status, Is.EqualTo(CargoFit.Verdict.Unknown));
            Assert.That(flags.Result, Is.Null);
            var blocked = H.Check(F.None, "K", 1, Manifest(), new[] { "Z", "A" });
            Assert.That(blocked.Status, Is.EqualTo(CargoFit.Verdict.Incompatible));
            Assert.That(blocked.Result, Is.Null);
        }

        [Test]
        public void InvalidTargetOrInputIsNotAShortage()
        {
            var items = Manifest();
            var scans = Array.Empty<string>();
            Assert.Throws<ArgumentNullException>(() => H.Check(F.Pallets, "K", 1, null, scans));
            Assert.Throws<ArgumentNullException>(() => H.Check(F.Pallets, "K", 1, items, null));
            Assert.Throws<ArgumentException>(() => H.Check(F.Pallets, " ", 1, items, scans));
            Assert.Throws<ArgumentOutOfRangeException>(() => H.Check(F.Pallets, "K", 0, items, scans));
            Assert.Throws<ArgumentException>(() => H.Check(F.Pallets, "K", 3, items, scans));
            Assert.Throws<ArgumentException>(() => H.Check(F.Pallets, "K", 1, Array.Empty<H.Item>(), scans));
            Assert.Throws<ArgumentException>(() => H.Check(F.Pallets, "K", 1, items, new[] { "Z", "A", null }));
        }

        [Test]
        public void ValidateEvenUnrelatedDefinitions()
        {
            var items = Manifest();
            var scans = new[] { "Z", "A" };
            void Check() => H.Check(F.Pallets, "K", 1, items, scans);
            items[3] = items[0];
            Assert.Throws<ArgumentException>(Check);
            items[3] = new H.Item("L", 2, "A");
            Assert.Throws<ArgumentException>(Check);
            items[3] = new H.Item(null, 2, "B");
            Assert.Throws<ArgumentException>(Check);
            items[3] = new H.Item("L", 2, " ");
            Assert.Throws<ArgumentException>(Check);
            items[3] = new H.Item("L", int.MinValue, "B");
            Assert.Throws<ArgumentOutOfRangeException>(Check);
        }
    }
}
