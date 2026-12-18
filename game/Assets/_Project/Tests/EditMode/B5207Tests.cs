using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.ChessCrates;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic packing data in grams.
    public class B5207Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void PreservesOrderAndClosesOnSectionChange()
        {
            var sets = new[] { new Set("z", "A", 4), new Set("a", "A", 4),
                new Set("b", "A", 1), new Set("c", "B", 2), new Set("d", "A", 3) };
            var original = (Set[])sets.Clone();
            for (int run = 0; run < 2; run++)
            {
                var result = Pack(Pallets | CargoFit.Feature.LooseBulk, sets, 2, 10, 3);
                Assert.That(result.Fit, Is.EqualTo(CargoFit.Verdict.Compatible));
                Assert.That(result.Status, Is.EqualTo(Outcome.Packed));
                Assert.That(result.Manifest.Count, Is.EqualTo(4));
                Check(result.Manifest[0], "A", 10, 1, "z", "a");
                Check(result.Manifest[1], "A", 3, 2, "b");
                Check(result.Manifest[2], "B", 4, 2, "c");
                Check(result.Manifest[3], "A", 5, 2, "d");
                Assert.That(sets, Is.EqualTo(original));
            }
        }

        static void Check(Crate crate, string section, long gross, int free, params string[] ids)
        {
            Assert.That(crate.SectionId, Is.EqualTo(section));
            Assert.That(crate.GrossG, Is.EqualTo(gross));
            Assert.That(crate.FreeSlots, Is.EqualTo(free));
            Assert.That(crate.SetIds, Is.EqualTo(ids));
        }

        [Test]
        public void SlotsAndOrdinalIds()
        {
            var result = Pack(Pallets, new[] { new Set("a", "S", 1), new Set("A", "S", 1) }, 0, 10, 1);
            Assert.That(result.Manifest.Count, Is.EqualTo(2));
            Check(result.Manifest[0], "S", 1, 0, "a");
            Check(result.Manifest[1], "S", 1, 0, "A");
        }

        [Test]
        public void SplitsBeforeOverflow()
        {
            var result = Pack(Pallets, new[] { new Set("x", "S", long.MaxValue - 1),
                new Set("y", "S", 1) }, 1, long.MaxValue, 2);
            Assert.That(result.Manifest.Count, Is.EqualTo(2));
            Check(result.Manifest[0], "S", long.MaxValue, 1, "x");
            Check(result.Manifest[1], "S", 2, 1, "y");
        }

        [Test]
        public void EmptyList()
        {
            var result = Pack(Pallets, new Set[0], 0, 1, 1);
            Assert.That(result.Status, Is.EqualTo(Outcome.Packed));
            Assert.That(result.Manifest, Is.Empty);
        }

        [TestCase(9L)]
        [TestCase(long.MaxValue)]
        public void CannotFitAlone(long mass)
        {
            var result = Pack(Pallets, new[] { new Set("x", "S", mass) }, 2, 10, 1);
            Assert.That(result.Status, Is.EqualTo(Outcome.Infeasible));
            Assert.That(result.Manifest, Is.Null);
        }

        [TestCase(null, CargoFit.Verdict.Unknown)]
        [TestCase(8, CargoFit.Verdict.Unknown)]
        [TestCase(0, CargoFit.Verdict.Incompatible)]
        public void ChecksVehicleFirst(int? flags, CargoFit.Verdict expected)
        {
            var result = Pack((CargoFit.Feature?)flags, null, -1, 0, 0);
            Assert.That(result.Fit, Is.EqualTo(expected));
            Assert.That(result.Status, Is.Null);
            Assert.That(result.Manifest, Is.Null);
        }

        [TestCase(null, "S", 1, 0, 1, 1)]
        [TestCase("x", " ", 1, 0, 1, 1)]
        [TestCase("x", "S", 0, 0, 1, 1)]
        [TestCase("x", "S", 1, -1, 1, 1)]
        [TestCase("x", "S", 1, 0, 0, 1)]
        [TestCase("x", "S", 1, 0, 1, 0)]
        public void InvalidFields(string id, string section, int mass, int tare, int max, int slots)
        {
            var result = Pack(Pallets, new[] { new Set(id, section, mass) }, tare, max, slots);
            Assert.That(result.Status, Is.EqualTo(Outcome.InvalidData));
            Assert.That(result.Manifest, Is.Null);
        }

        [Test]
        public void MissingListAndDuplicateAcrossSections()
        {
            Assert.That(Pack(Pallets, null, 0, 1, 1).Status, Is.EqualTo(Outcome.InvalidData));
            var sets = new[] { new Set("x", "A", 2), new Set("x", "B", 1) };
            Assert.That(Pack(Pallets, sets, 0, 1, 1).Status, Is.EqualTo(Outcome.InvalidData));
        }
    }
}
