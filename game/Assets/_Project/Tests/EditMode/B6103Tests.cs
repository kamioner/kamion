using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.FossilTourInsets;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: all fixture dimensions in mm.
    public class B6103Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        private static readonly Specimen Sample = new Specimen("z", 8, 4, 1, true);
        private static readonly Recess Exact = new Recess("R", 6, 10);

        [Test]
        public void SmallestAreaWinsEvenWhenRotationIsNeeded()
        {
            var result = Assign(Pallets | CargoFit.Feature.Refrigeration, new[] { Sample },
                new[] { new Recess("A", 11, 6), new Recess("B", 5, 11), Exact });
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Status);
            Assert.AreEqual(("z", "R", true), result.Result.Placements[0]);
            Assert.IsEmpty(result.Result.Missing);
        }

        [Test]
        public void ForbiddenTurnDoesNotConsumeRecessAndFirstFitCannotBeReused()
        {
            var plan = Assign(Pallets, new[] { new Specimen("x", 8, 4, 1, false), Sample,
                new Specimen("a", 1, 1, 0, true) }, new[] { Exact }).Result;
            Assert.AreEqual(new[] { ("z", "R", true) }, plan.Placements);
            Assert.AreEqual(new[] { "x", "a" }, plan.Missing);
        }

        [Test]
        public void OneMillimetreShortOnEitherAxis()
        {
            var plan = Assign(Pallets, new[] { Sample },
                new[] { new Recess("r", 5, 10), new Recess("s", 6, 9) }).Result;
            Assert.IsEmpty(plan.Placements);
            Assert.AreEqual(new[] { "z" }, plan.Missing);
        }

        [Test]
        public void OrdinalTieAndStableInputs()
        {
            var items = new[] { Sample, new Specimen("a", 2, 1, 0, false) };
            var slots = new[] { new Recess("a", 12, 10), new Recess("Z", 10, 12) };
            var first = Assign(Pallets, items, slots).Result;
            Assert.AreEqual(new[] { ("z", "Z", false), ("a", "a", false) }, first.Placements);
            Assert.AreEqual(first.Placements, Assign(Pallets, items, slots).Result.Placements);
            Assert.AreEqual("a", slots[0].Id);
            Assert.AreEqual("z", items[0].Id);
        }

        [Test]
        public void GatePrecedesValidation()
        {
            var unknown = Assign(null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Status);
            Assert.IsNull(unknown.Result);
            var unsupported = Assign((CargoFit.Feature)9, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unsupported.Status);
            Assert.IsNull(unsupported.Result);
            var denied = Assign(CargoFit.Feature.None, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, denied.Status);
            Assert.IsNull(denied.Result);
        }

        [Test]
        public void RejectsAbsentCollectionsAndBadIds()
        {
            var items = new[] { Sample };
            var slots = new[] { Exact };
            Assert.Throws<ArgumentNullException>(() => Assign(Pallets, null, slots));
            Assert.Throws<ArgumentNullException>(() => Assign(Pallets, items, null));
            Assert.Throws<ArgumentException>(() => Assign(Pallets, new[] { new Specimen(null, 1, 1, 0, false) }, slots));
            Assert.Throws<ArgumentException>(() => Assign(Pallets, items, new[] { new Recess(" ", 1, 1) }));
            Assert.Throws<ArgumentException>(() => Assign(Pallets, new[] { Sample, Sample }, slots));
            Assert.Throws<ArgumentException>(() => Assign(Pallets, items, new[] { Exact, Exact }));
        }

        [Test]
        public void RejectsInvalidDimensionsAndOverflowEvenWithoutSlots()
        {
            var empty = Array.Empty<Recess>();
            Assert.Throws<ArgumentOutOfRangeException>(() => Assign(Pallets, new[] { new Specimen("s", 0, 1, 0, true) }, empty));
            Assert.Throws<ArgumentOutOfRangeException>(() => Assign(Pallets, new[] { new Specimen("s", 1, 1, -1, true) }, empty));
            Assert.Throws<ArgumentOutOfRangeException>(() => Assign(Pallets, new[] { Sample }, new[] { new Recess("r", 1, -1) }));
            Assert.Throws<OverflowException>(() => Assign(Pallets, new[] { new Specimen("s", 1, int.MaxValue, 1, true) }, empty));
            Assert.Throws<OverflowException>(() => Assign(Pallets, new[] { new Specimen("s", 1, 1, int.MaxValue, true) }, empty));
        }

        [Test]
        public void AreaUsesWideArithmetic()
        {
            var plan = Assign(Pallets, new[] { Sample }, new[] {
                new Recess("A", int.MaxValue, int.MaxValue), Exact }).Result;
            Assert.AreEqual("R", plan.Placements[0].RecessId);
        }
    }
}
