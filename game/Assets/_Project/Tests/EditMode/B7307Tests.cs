using System;
using Game.Gameplay;
using NUnit.Framework;
using Route = Game.Gameplay.BalloonMeetRoute;
using Pallet = Game.Gameplay.BalloonMeetRoute.Pallet;

namespace Game.Tests.EditMode
{
    public class B7307Tests
    {
        // WORKING_VALUE: synthetic manifest and identifiers.
        private const CargoFit.Feature Truck = CargoFit.Feature.Pallets;

        [Test]
        public void OnlyPendingPalletsOfSelectedMeetMove()
        {
            var input = new[]
            {
                new Pallet("z", "M", "A", false),
                new Pallet("b", "M", "A", true),
                new Pallet("Z", "M", "A", false),
                new Pallet("B", "M", "A", true),
                new Pallet("p", "m", "A", false),
                new Pallet("q", "m", "A", true),
                new Pallet("r", "M", "C", true),
                new Pallet("s", "M", "C", false)
            };
            var before = (Pallet[])input.Clone();
            var result = Route.Relocate(input, "M", "C", Truck | CargoFit.Feature.LooseBulk);
            var expected = (Pallet[])before.Clone();
            expected[0] = new Pallet("z", "M", "C", false);
            expected[2] = new Pallet("Z", "M", "C", false);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Status);
            Assert.AreEqual(expected, result.Route.Pallets);
            Assert.AreEqual(new[] { "Z", "z" }, result.Route.ChangedIds);
            Assert.AreEqual(new[] { "B", "b" }, result.Route.ContactIds);
            input[0] = default;
            Assert.AreEqual(expected, result.Route.Pallets);
            Assert.AreEqual(before[2], input[2]);
        }

        [Test]
        public void RepeatKeepsOutstandingContactAndDoesNotMutateInput()
        {
            var input = new[] { new Pallet("1", "M", "A", false), new Pallet("2", "M", "A", true) };
            var copy = (Pallet[])input.Clone();
            var first = Route.Relocate(input, "M", "C", Truck).Route;
            var again = Route.Relocate(input, "M", "C", Truck).Route;
            var repeat = Route.Relocate(first.Pallets, "M", "C", Truck).Route;
            Assert.AreEqual(copy, input);
            Assert.AreEqual(first.Pallets, again.Pallets);
            Assert.AreEqual(first.ChangedIds, again.ChangedIds);
            Assert.AreEqual(first.Pallets, repeat.Pallets);
            Assert.IsEmpty(repeat.ChangedIds);
            Assert.AreEqual(new[] { "2" }, repeat.ContactIds);
        }

        [Test]
        public void EmptyManifestIsValid()
        {
            var result = Route.Relocate(Array.Empty<Pallet>(), "M", "C", Truck).Route;
            Assert.IsEmpty(result.Pallets);
            Assert.IsEmpty(result.ChangedIds);
            Assert.IsEmpty(result.ContactIds);
        }

        [Test]
        public void InvalidManifestOrInstructionThrows()
        {
            var empty = Array.Empty<Pallet>();
            Assert.Throws<ArgumentNullException>(() => Route.Relocate(null, "M", "C", Truck));
            Assert.Throws<ArgumentException>(() => Route.Relocate(empty, " ", "C", Truck));
            Assert.Throws<ArgumentException>(() => Route.Relocate(empty, "M", null, Truck));
            Assert.Throws<ArgumentException>(() => Route.Relocate(new Pallet[1], "M", "C", Truck));
            var missingMeet = new[] { new Pallet("1", "", "A", false) };
            var badSite = new[] { new Pallet("1", "other", " A", true) };
            Assert.Throws<ArgumentException>(() => Route.Relocate(missingMeet, "M", "C", Truck));
            Assert.Throws<ArgumentException>(() => Route.Relocate(badSite, "M", "C", Truck));
            var duplicate = new[] { new Pallet("1", "M", "A", false), new Pallet("1", "other", "A", true) };
            Assert.Throws<ArgumentException>(() => Route.Relocate(duplicate, "M", "C", Truck));
        }

        [Test]
        public void CargoFitBlocksWithoutResult()
        {
            var input = new[] { new Pallet("1", "M", "A", false) };
            var missing = Route.Relocate(input, "M", "C", null);
            var unknown = Route.Relocate(input, "M", "C", (CargoFit.Feature)9);
            var blocked = Route.Relocate(input, "M", "C", CargoFit.Feature.None);
            Assert.AreEqual(CargoFit.Verdict.Unknown, missing.Status);
            Assert.IsNull(missing.Route);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Status);
            Assert.IsNull(unknown.Route);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, blocked.Status);
            Assert.IsNull(blocked.Route);
        }
    }
}
