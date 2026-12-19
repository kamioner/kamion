using System;
using Game.Gameplay;
using NUnit.Framework;
using Device = Game.Gameplay.RegattaTimingPair.Device;
using static Game.Gameplay.RegattaTimingPair;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: fictional regatta inventory.
    public class B9308Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void MatchesByChannelThenOrdinalIdAndKeepsSurplus()
        {
            var a = new Device("T2", "A");
            var b = new Device("T10", "A");
            var c = new Device("T3", "A");
            var d = new Device("T1", "B");
            var x = new Device("Ra", "A");
            var y = new Device("RZ", "A");
            var z = new Device("R2", "B");
            var w = new Device("R1", "B");
            var match = Match(Pallets, new[] { d, c, a, b }, new[] { z, x, w, y });

            Assert.That(match.Verdict, Is.EqualTo(CargoFit.Verdict.Compatible));
            Assert.That(match.Result.HasPair, Is.True);
            Assert.That(match.Result.Pairs, Is.EqualTo(new[] { (b, y), (a, x), (d, w) }));
            Assert.That(match.Result.FreeTransmitters, Is.EqualTo(new[] { c }));
            Assert.That(match.Result.FreeReceivers, Is.EqualTo(new[] { z }));
        }

        [Test]
        public void DifferentChannelSpellingsLeaveAllDevicesFree()
        {
            var tx = new[] { new Device("T", "01"), new Device("U", "a") };
            var rx = new[] { new Device("R", "1"), new Device("S", "A") };
            var result = Match(Pallets, tx, rx).Result;
            Assert.That(result.HasPair, Is.False);
            Assert.That(result.Pairs, Is.Empty);
            Assert.That(result.FreeTransmitters, Is.EqualTo(tx));
            Assert.That(result.FreeReceivers, Is.EqualTo(rx));
        }

        [Test]
        public void ChecksPalletsBeforeInventory()
        {
            var unknown = Match(null, null, null);
            Assert.That(unknown.Verdict, Is.EqualTo(CargoFit.Verdict.Unknown));
            Assert.That(unknown.Result, Is.Null);
            var blocked = Match(CargoFit.Feature.None, null, null);
            Assert.That(blocked.Verdict, Is.EqualTo(CargoFit.Verdict.Incompatible));
            Assert.That(blocked.Result, Is.Null);
        }

        [Test]
        public void RejectsMissingFieldsAndDuplicateIds()
        {
            var item = new Device("T", "A");
            var empty = Array.Empty<Device>();
            Assert.Throws<ArgumentNullException>(() => Match(Pallets, null, empty));
            Assert.Throws<ArgumentNullException>(() => Match(Pallets, empty, null));
            Assert.Throws<ArgumentException>(() => Match(Pallets, new[] { new Device(" ", "A") }, empty));
            Assert.Throws<ArgumentException>(() => Match(Pallets, empty, new[] { new Device("R", null) }));
            Assert.Throws<ArgumentException>(() => Match(Pallets, new[] { item, item }, empty));
            Assert.Throws<ArgumentException>(() => Match(Pallets, new[] { item }, new[] { new Device("T", "B") }));
        }

        [Test]
        public void RepeatedAndPermutedInputsGiveSamePairsWithoutMutation()
        {
            var a = new Device("A", "1");
            var b = new Device("B", "1");
            var x = new Device("X", "1");
            var y = new Device("Y", "1");
            var tx = new[] { b, a };
            var rx = new[] { y, x };
            var first = Match(Pallets, tx, rx).Result;
            Assert.That(Match(Pallets, tx, rx).Result.Pairs, Is.EqualTo(first.Pairs));
            Assert.That(Match(Pallets, new[] { a, b }, new[] { x, y }).Result.Pairs, Is.EqualTo(first.Pairs));
            Assert.That(tx, Is.EqualTo(new[] { b, a }));
            Assert.That(rx, Is.EqualTo(new[] { y, x }));
        }
    }
}
