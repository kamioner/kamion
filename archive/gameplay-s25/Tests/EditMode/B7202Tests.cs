using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.VeloPartsTubes;
using F = Game.Gameplay.CargoFit.Feature;
using V = Game.Gameplay.CargoFit.Verdict;

namespace Game.Tests.EditMode
{
    // All sample measurements are WORKING_VALUE.
    public class B7202Tests
    {
        [Test]
        public void DescendingMinimaUseShortestEligibleTubeOnce()
        {
            var rims = new[] { new Rim("low", "P", 30), new Rim("high", "P", 60),
                new Rim("mid", "P", 50), new Rim("other", "S", 55) };
            var tubes = new[] { new Tube("long", "P", 70), new Tube("exact", "P", 60),
                new Tube("short", "P", 29), new Tube("s", "S", 80) };
            var run = Allocate(F.Pallets | F.Refrigeration, rims, tubes);
            Assert.AreEqual(V.Compatible, run.Status);
            CollectionAssert.AreEqual(new[] { ("high", "exact"), ("other", "s"), ("mid", "long") },
                run.Result.Matches);
            CollectionAssert.AreEqual(new[] { "low" }, run.Result.UnservedRimIds);
        }

        [Test]
        public void WrongTypeAndShortValveLeaveOrderedShortages()
        {
            var plan = Allocate(F.Pallets, new[] { new Rim("a", "P", 1), new Rim("Z", "P", 1),
                new Rim("z", "S", 41) }, new[] { new Tube("p", "p", 80), new Tube("s", "S", 40) }).Result;
            Assert.IsEmpty(plan.Matches);
            CollectionAssert.AreEqual(new[] { "z", "Z", "a" }, plan.UnservedRimIds);
        }

        [Test]
        public void OrdinalTiesRepeatWithoutChangingInputs()
        {
            var rims = new[] { new Rim("a", "P", 40), new Rim("Z", "P", 40) };
            var tubes = new[] { new Tube("b", "P", 42), new Tube("Y", "P", 42) };
            var first = Allocate(F.Pallets, rims, tubes).Result;
            CollectionAssert.AreEqual(new[] { ("Z", "Y"), ("a", "b") }, first.Matches);
            Assert.AreEqual("a", rims[0].Id);
            Assert.AreEqual("b", tubes[0].Id);
            CollectionAssert.AreEqual(first.Matches, Allocate(F.Pallets, rims, tubes).Result.Matches);
            Array.Reverse(rims);
            Array.Reverse(tubes);
            CollectionAssert.AreEqual(first.Matches, Allocate(F.Pallets, rims, tubes).Result.Matches);
        }

        [Test]
        public void PositiveIntBoundaries()
        {
            var plan = Allocate(F.Pallets, new[] { new Rim("r", "P", int.MaxValue), new Rim("q", "P", 1) },
                new[] { new Tube("t", "P", 1), new Tube("u", "P", int.MaxValue) }).Result;
            CollectionAssert.AreEqual(new[] { ("r", "u"), ("q", "t") }, plan.Matches);
            Assert.IsEmpty(plan.UnservedRimIds);
        }

        [Test]
        public void CargoGatePrecedesInputValidation()
        {
            Assert.AreEqual((V.Unknown, (Plan)null), Allocate(null, null, null));
            Assert.AreEqual((V.Unknown, (Plan)null), Allocate((F)128, null, null));
            Assert.AreEqual((V.Incompatible, (Plan)null), Allocate(F.None, null, null));
            Assert.AreEqual((V.Incompatible, (Plan)null), Allocate(F.Refrigeration, null, null));
        }

        [Test]
        public void RejectsMissingAndDuplicateDefinitions()
        {
            var rims = new[] { new Rim("r", "P", 40), new Rim("r", "S", 50) };
            var tubes = new[] { new Tube("t", "P", 40), new Tube("t", "P", 40) };
            Assert.Throws<ArgumentNullException>(() => Allocate(F.Pallets, null, tubes));
            Assert.Throws<ArgumentNullException>(() => Allocate(F.Pallets, rims, null));
            Assert.Throws<ArgumentException>(() => Allocate(F.Pallets, rims, Array.Empty<Tube>()));
            Assert.Throws<ArgumentException>(() => Allocate(F.Pallets, Array.Empty<Rim>(), tubes));
        }

        [Test]
        public void RejectsInvalidFieldsEvenWhenNoMatchIsPossible()
        {
            void BadRim(Rim rim) => Allocate(F.Pallets, new[] { rim }, Array.Empty<Tube>());
            void BadTube(Tube tube) => Allocate(F.Pallets, Array.Empty<Rim>(), new[] { tube });
            Assert.Throws<ArgumentException>(() => BadRim(new Rim(null, "P", 1)));
            Assert.Throws<ArgumentException>(() => BadTube(new Tube(" ", "P", 1)));
            Assert.Throws<ArgumentException>(() => BadRim(new Rim("r", "", 1)));
            Assert.Throws<ArgumentException>(() => BadTube(new Tube("t", null, 1)));
            Assert.Throws<ArgumentOutOfRangeException>(() => BadRim(new Rim("r", "P", 0)));
            Assert.Throws<ArgumentOutOfRangeException>(() => BadTube(new Tube("t", "P", int.MinValue)));
        }
    }
}
