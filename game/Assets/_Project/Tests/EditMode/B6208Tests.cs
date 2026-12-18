using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.GelatoDoors;
using static Game.Gameplay.GelatoDoors.Door;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic report IDs and simulation minutes.
    public sealed class B6208Tests
    {
        const CargoFit.Feature Both = CargoFit.Feature.Pallets | CargoFit.Feature.Refrigeration;

        [Test]
        public void ClipsBothEndsAndCountsOverlapOnceAcrossMidnight()
        {
            var reports = new[] {
                new Report("z", Rear, 1450, 1470),
                new Report("a", Side, 1420, 1440),
                new Report("b", Rear, 1435, 1442)
            };
            var original = (Report[])reports.Clone();
            var expected = (Status.Measured, 22L, 12L);
            Assert.AreEqual(expected, Measure(Both, 1430, 1460, reports));
            Assert.AreEqual(expected, Measure(Both, 1430, 1460, reports));
            CollectionAssert.AreEqual(original, reports);
            Array.Reverse(reports);
            Assert.AreEqual(expected, Measure(Both, 1430, 1460, reports));
        }

        [Test]
        public void NestedReportsDoNotShortenRunAndTouchingDoorsContinueIt()
        {
            var reports = new[] {
                new Report("a", Rear, 1, 4), new Report("A", Rear, 1, 8),
                new Report("b", Side, 2, 3), new Report("c", Side, 8, 11),
                new Report("d", Rear, 12, 13)
            };
            Assert.AreEqual((Status.Measured, 11L, 10L), Measure(Both, 0, 14, reports));
        }

        [Test]
        public void EmptyAndOutsideReportsGiveZero()
        {
            Assert.AreEqual((Status.Measured, 0L, 0L), Measure(Both, 3, 5, Array.Empty<Report>()));
            Assert.AreEqual((Status.Measured, 0L, 0L), Measure(Both, 3, 5, new[] {
                new Report("a", Side, 0, 3), new Report("b", Rear, 5, 7) }));
        }

        [Test]
        public void FullRangeDoesNotOverflow()
        {
            Assert.AreEqual((Status.Measured, long.MaxValue, long.MaxValue),
                Measure(Both, 0, long.MaxValue, new[] {
                    new Report("x", Rear, 0, long.MaxValue - 1),
                    new Report("y", Side, 1, long.MaxValue) }));
        }

        [Test]
        public void CargoVerdictPrecedesValidation()
        {
            Assert.AreEqual((Status.Unknown, 0L, 0L), Measure(null, 0, 1, null));
            Assert.AreEqual((Status.Unknown, 0L, 0L), Measure((CargoFit.Feature)128, 0, 1, null));
            Assert.AreEqual((Status.Incompatible, 0L, 0L), Measure(CargoFit.Feature.Pallets, 0, 1, null));
            Assert.AreEqual((Status.Incompatible, 0L, 0L), Measure(CargoFit.Feature.Refrigeration, 0, 1, null));
        }

        [Test]
        public void RejectsInvalidStopsAndMissingReports()
        {
            var invalid = (Status.InvalidData, 0L, 0L);
            Assert.AreEqual(invalid, Measure(Both, 0, 1, null));
            Assert.AreEqual(invalid, Measure(Both, -1, 1, Array.Empty<Report>()));
            Assert.AreEqual(invalid, Measure(Both, 1, 1, Array.Empty<Report>()));
            Assert.AreEqual(invalid, Measure(Both, 2, 1, Array.Empty<Report>()));
        }

        [Test]
        public void RejectsBadReportEvenOutsideStopWithoutPartialResult()
        {
            var valid = new Report("x", Rear, 3, 4);
            foreach (var bad in new[] {
                new Report(null, Side, 1, 2), new Report(" ", Side, 1, 2),
                new Report("x", Side, 1, 2), new Report("y", (Door)2, 1, 2),
                new Report("y", Rear, -1, 2), new Report("y", Rear, 2, 2),
                new Report("y", Rear, 2, 1) })
                Assert.AreEqual((Status.InvalidData, 0L, 0L), Measure(Both, 3, 5, new[] { valid, bad }));
        }
    }
}
