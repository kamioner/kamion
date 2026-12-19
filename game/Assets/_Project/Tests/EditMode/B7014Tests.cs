using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.DetourRepair;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic panel IDs, checklist and inspection history.
    public sealed class B7014Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        private readonly string[] panels = { "P" };
        private readonly Point[] points =
        {
            new Point("frame", true), new Point("foot", true), new Point("paint", false)
        };
        private readonly Inspection[] none = Array.Empty<Inspection>();

        [Test]
        public void PartitionsOrdinallyAndRepeatsWithoutChangingInputs()
        {
            string[] ids = { "a", "Z", "C", "B", "A", "b" };
            var events = new[]
            {
                new Inspection("a", "foot", false), new Inspection("C", "frame", true),
                new Inspection("Z", "frame", false), new Inspection("a", "frame", false),
                new Inspection("B", "paint", true), new Inspection("Z", "foot", false),
                new Inspection("b", "foot", false)
            };
            var original = (Inspection[])events.Clone();
            var definitions = (Point[])points.Clone();
            for (int run = 0; run < 2; run++)
            {
                var sorted = Sort(Pallets | CargoFit.Feature.Refrigeration, ids, points, events);
                Assert.AreEqual(CargoFit.Verdict.Compatible, sorted.Status);
                CollectionAssert.AreEqual(new[] { "Z", "a" }, sorted.Result.Ready);
                CollectionAssert.AreEqual(new[] { "B", "C" }, sorted.Result.Repair);
                CollectionAssert.AreEqual(new[] { "A", "b" }, sorted.Result.Recheck);
            }
            CollectionAssert.AreEqual(new[] { "a", "Z", "C", "B", "A", "b" }, ids);
            CollectionAssert.AreEqual(original, events);
            CollectionAssert.AreEqual(definitions, points);
        }

        [Test]
        public void LaterPassCannotClearDefectEvenWithFullCoverage()
        {
            var events = new[] { new Inspection("P", "frame", true),
                new Inspection("P", "frame", false), new Inspection("P", "foot", false) };
            CollectionAssert.AreEqual(panels, Sort(Pallets, panels, points, events).Result.Repair);
        }

        [Test]
        public void MissingOrRepeatedChecksRequireReinspection()
        {
            CollectionAssert.AreEqual(panels, Sort(Pallets, panels, points, none).Result.Recheck);
            var events = new[] { new Inspection("P", "foot", false),
                new Inspection("P", "foot", false), new Inspection("P", "paint", false) };
            CollectionAssert.AreEqual(panels, Sort(Pallets, panels, points, events).Result.Recheck);
        }

        [Test]
        public void RejectsUnknownReferencesEvenAfterDefect()
        {
            Assert.Throws<ArgumentException>(() => Sort(Pallets, panels, points,
                new[] { new Inspection("P", "foot", true), new Inspection("P", "Frame", false) }));
            Assert.Throws<ArgumentException>(() => Sort(Pallets, panels, points,
                new[] { new Inspection("p", "frame", true) }));
            Assert.Throws<ArgumentException>(() => Sort(Pallets, panels, points, new Inspection[1]));
        }

        [Test]
        public void RejectsMalformedOrDuplicateDefinitions()
        {
            Assert.Throws<ArgumentException>(() => Sort(Pallets, new[] { "P", "P" }, points, none));
            Assert.Throws<ArgumentException>(() => Sort(Pallets, new[] { " P" }, points, none));
            Assert.Throws<ArgumentException>(() => Sort(Pallets, panels, new Point[1], none));
            Assert.Throws<ArgumentException>(() => Sort(Pallets, panels,
                new[] { points[0], new Point("frame", false) }, none));
            Assert.Throws<ArgumentException>(() => Sort(Pallets, panels, new[] { points[2] }, none));
            Assert.Throws<ArgumentException>(() => Sort(Pallets, panels, Array.Empty<Point>(), none));
        }

        [Test]
        public void RejectsNullCollections()
        {
            Assert.Throws<ArgumentNullException>(() => Sort(Pallets, null, points, none));
            Assert.Throws<ArgumentNullException>(() => Sort(Pallets, panels, null, none));
            Assert.Throws<ArgumentNullException>(() => Sort(Pallets, panels, points, null));
        }

        [Test]
        public void CargoGatePrecedesOperation()
        {
            var missing = Sort(null, null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, missing.Status);
            Assert.IsNull(missing.Result);
            var invalid = Sort((CargoFit.Feature)(-1), panels, points, none);
            Assert.AreEqual(CargoFit.Verdict.Unknown, invalid.Status);
            Assert.IsNull(invalid.Result);
            var blocked = Sort(CargoFit.Feature.None, panels, points, none);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, blocked.Status);
            Assert.IsNull(blocked.Result);
        }
    }
}
