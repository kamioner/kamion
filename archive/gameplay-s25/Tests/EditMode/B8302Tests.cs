using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.ArchiveCrates;
using Feature = Game.Gameplay.CargoFit.Feature;
using Verdict = Game.Gameplay.CargoFit.Verdict;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE — wymiary i masy wyłącznie do testów.
    public class B8302Tests
    {
        [Test]
        public void PreservesOrderAndClosesOnWidthThenMass()
        {
            var boxes = new[] { new Box("Z", 7, 2), new Box("a", 4, 8),
                new Box("A", 1, 1), new Box("B", 2, 2) };
            var original = (Box[])boxes.Clone();
            for (int i = 0; i < 2; i++)
            {
                var result = Pack(Feature.Pallets | Feature.Refrigeration, 10, 10, boxes);
                Assert.That(result.Verdict, Is.EqualTo(Verdict.Compatible));
                Assert.That(result.Status, Is.EqualTo(Outcome.Packed));
                Assert.That(result.Crates.Count, Is.EqualTo(3));
                CheckCrate(result.Crates[0], 3, 8, "Z");
                CheckCrate(result.Crates[1], 5, 1, "a", "A");
                CheckCrate(result.Crates[2], 8, 8, "B");
                Assert.That(boxes, Is.EqualTo(original));
            }
        }

        static void CheckCrate(Crate crate, long width, long mass, params string[] ids)
        {
            Assert.That(crate.BoxIds, Is.EqualTo(ids));
            Assert.That(crate.FreeWidthMm, Is.EqualTo(width));
            Assert.That(crate.FreeMassG, Is.EqualTo(mass));
        }

        [Test]
        public void ExactFillHasNoTrailingCrate()
        {
            var result = Pack(Feature.Pallets, 10, 20, new[] { new Box("x", 4, 13), new Box("y", 6, 7) });
            Assert.That(result.Crates.Count, Is.EqualTo(1));
            CheckCrate(result.Crates[0], 0, 0, "x", "y");
        }

        [Test]
        public void EmptyManifestNeedsNoCrates()
        {
            var result = Pack(Feature.Pallets, 1, 1, System.Array.Empty<Box>());
            Assert.That(result.Status, Is.EqualTo(Outcome.Packed));
            Assert.That(result.Crates, Is.Empty);
        }

        [Test]
        public void DoesNotOverflowAtMaximumCapacity()
        {
            const long limit = long.MaxValue;
            var result = Pack(Feature.Pallets, limit, limit,
                new[] { new Box("x", limit, limit), new Box("y", 1, 1) });
            Assert.That(result.Crates.Count, Is.EqualTo(2));
            CheckCrate(result.Crates[0], 0, 0, "x");
            CheckCrate(result.Crates[1], limit - 1, limit - 1, "y");
        }

        [TestCase(11, 1)]
        [TestCase(1, 11)]
        public void OversizedBoxIsInfeasible(int width, int mass)
        {
            var result = Pack(Feature.Pallets, 10, 10, new[] { new Box("x", width, mass) });
            Assert.That(result.Status, Is.EqualTo(Outcome.Infeasible));
            Assert.That(result.Crates, Is.Null);
        }

        [TestCase(null, Verdict.Unknown)]
        [TestCase((Feature)8, Verdict.Unknown)]
        [TestCase(Feature.None, Verdict.Incompatible)]
        public void ChecksVehicleBeforeManifest(Feature? declared, Verdict expected)
        {
            var result = Pack(declared, 0, 0, null);
            Assert.That(result.Verdict, Is.EqualTo(expected));
            Assert.That(result.Status, Is.Null);
            Assert.That(result.Crates, Is.Null);
        }

        [TestCase(0, 10, "x", 1, 1)]
        [TestCase(10, -1, "x", 1, 1)]
        [TestCase(10, 10, null, 1, 1)]
        [TestCase(10, 10, " ", 1, 1)]
        [TestCase(10, 10, "x", -1, 1)]
        [TestCase(10, 10, "x", 1, 0)]
        public void InvalidRangesOrId(int width, int mass, string id, int boxWidth, int boxMass)
        {
            var result = Pack(Feature.Pallets, width, mass, new[] { new Box(id, boxWidth, boxMass) });
            Assert.That(result.Status, Is.EqualTo(Outcome.InvalidData));
            Assert.That(result.Crates, Is.Null);
        }

        [Test]
        public void RejectsMissingManifestAndDuplicateEvenAfterOversize()
        {
            Assert.That(Pack(Feature.Pallets, 1, 1, null).Status, Is.EqualTo(Outcome.InvalidData));
            var result = Pack(Feature.Pallets, 1, 1, new[] { new Box("x", 2, 1), new Box("x", 1, 1) });
            Assert.That(result.Status, Is.EqualTo(Outcome.InvalidData));
            Assert.That(result.Crates, Is.Null);
        }
    }
}
