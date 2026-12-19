using System;
using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.BookRelayDryTransfer;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: all sample IDs, windows and limits.
    public class B7408Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        private static readonly Window[] Dry = Array.Empty<Window>();
        private static readonly Carton Box = new Carton("B", new Window(10, 20), 0);

        [Test]
        public void ClipsUnionAndPreservesEventOrderAndInputs()
        {
            var rain = new[] { new Window(18, 30), new Window(8, 13), new Window(8, 13),
                new Window(12, 15), new Window(10, 11) };
            var boxes = new[] { Box, new Carton("A", Box.Transfer, 7),
                new Carton("a", new Window(15, 19), 1) };
            var result = Evaluate(Pallets | CargoFit.Feature.Refrigeration, boxes, rain);
            Assert.That(result.Status, Is.EqualTo(CargoFit.Verdict.Compatible));
            var rows = result.Exposures;
            Assert.That(rows.Count, Is.EqualTo(3));
            Assert.That(rows[0].Id, Is.EqualTo("B"));
            Assert.That(rows[0].WetMinutes, Is.EqualTo(7L));
            Assert.That(rows[0].Exceeded, Is.True);
            Assert.That(rows[1].Id, Is.EqualTo("A"));
            Assert.That(rows[1].WetMinutes, Is.EqualTo(7L));
            Assert.That(rows[1].Exceeded, Is.False);
            Assert.That(rows[2].WetMinutes, Is.EqualTo(1L));
            Assert.That(rows[2].Exceeded, Is.False);
            Assert.That(boxes[0].Id, Is.EqualTo("B"));
            Assert.That(rain[0].From, Is.EqualTo(18L));
            Assert.That(Evaluate(Pallets, boxes, rain).Exposures, Is.EqualTo(rows));
        }

        [Test]
        public void TouchingEitherEndAndDryWeatherGiveZero()
        {
            var rain = new[] { new Window(0, 10), new Window(20, 25) };
            var row = Evaluate(Pallets, new[] { Box }, rain).Exposures[0];
            Assert.That(row.WetMinutes, Is.Zero);
            Assert.That(row.Exceeded, Is.False);
            Assert.That(Evaluate(Pallets, new[] { Box }, Dry).Exposures[0].WetMinutes, Is.Zero);
        }

        [Test]
        public void ContinuousMinutesAcrossMidnightAndAtLongBoundary()
        {
            var boxes = new[] { new Carton("N", new Window(1439, 1441), 1),
                new Carton("M", new Window(0, long.MaxValue), long.MaxValue) };
            var rain = new[] { new Window(0, 1440), new Window(1440, long.MaxValue),
                new Window(1440, long.MaxValue) };
            var rows = Evaluate(Pallets, boxes, rain).Exposures;
            Assert.That(rows[0].WetMinutes, Is.EqualTo(2L));
            Assert.That(rows[0].Exceeded, Is.True);
            Assert.That(rows[1].WetMinutes, Is.EqualTo(long.MaxValue));
            Assert.That(rows[1].Exceeded, Is.False);
        }

        [Test]
        public void BlockedCoursesReturnOnlyVerdict()
        {
            var absent = Evaluate(null, null, null);
            Assert.That(absent.Status, Is.EqualTo(CargoFit.Verdict.Unknown));
            Assert.That(absent.Exposures, Is.Null);
            var unknown = Evaluate((CargoFit.Feature)8 | Pallets, new[] { Box }, Dry);
            Assert.That(unknown.Status, Is.EqualTo(CargoFit.Verdict.Unknown));
            Assert.That(unknown.Exposures, Is.Null);
            var blocked = Evaluate(CargoFit.Feature.None, new[] { Box }, Dry);
            Assert.That(blocked.Status, Is.EqualTo(CargoFit.Verdict.Incompatible));
            Assert.That(blocked.Exposures, Is.Null);
        }

        [Test]
        public void RejectsMissingOrDuplicateDefinitions()
        {
            Assert.Throws<ArgumentNullException>(() => Evaluate(Pallets, null, Dry));
            Assert.Throws<ArgumentNullException>(() => Evaluate(Pallets, new[] { Box }, null));
            Assert.Throws<ArgumentException>(() => Evaluate(Pallets, Array.Empty<Carton>(), Dry));
            Assert.Throws<ArgumentException>(() => Evaluate(Pallets, new[] { Box, Box }, Dry));
            Assert.Throws<ArgumentException>(() => Evaluate(Pallets, new[] { new Carton(null, Box.Transfer, 0) }, Dry));
            Assert.Throws<ArgumentException>(() => Evaluate(Pallets, new[] { new Carton(" ", Box.Transfer, 0) }, Dry));
            Assert.Throws<ArgumentException>(() => Evaluate(Pallets, new[] { new Carton(" B", Box.Transfer, 0) }, Dry));
        }

        [Test]
        public void RejectsInvalidRangesEvenOutsideTransfer()
        {
            var boxes = new[] { Box };
            Assert.Throws<ArgumentException>(() => Evaluate(Pallets, boxes, new[] { new Window(-1, 2) }));
            Assert.Throws<ArgumentException>(() => Evaluate(Pallets, boxes, new[] { new Window(22, 22) }));
            Assert.Throws<ArgumentException>(() => Evaluate(Pallets, boxes, new[] { new Window(25, 22) }));
            Assert.Throws<ArgumentException>(() => Evaluate(Pallets, new[] { new Carton("X", Box.Transfer, -1) }, Dry));
            Assert.Throws<ArgumentException>(() => Evaluate(Pallets, new[] { new Carton("X", new Window(3, 2), 0) }, Dry));
        }
    }
}
