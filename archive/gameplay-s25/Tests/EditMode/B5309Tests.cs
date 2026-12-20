using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.LoomDock;
using Feature = Game.Gameplay.CargoFit.Feature;
using Verdict = Game.Gameplay.CargoFit.Verdict;

namespace Game.Tests
{
    // WORKING_VALUE: simulation minutes and calendar IDs.
    public sealed class B5309Tests
    {
        private static Window[] Open(long from, long to) => new[] { new Window("A", from, to) };

        [Test]
        public void TouchingChainsOnBothSidesFinishExactlyAtClosing()
        {
            var ramp = new[] { new Window("B", 1440, 1460), new Window("A", 1420, 1440) };
            var crew = new[] { new Window("A", 1430, 1450), new Window("B", 1450, 1470) };
            var result = Plan(Feature.Pallets | Feature.Refrigeration, 1425, 30, ramp, crew);
            Assert.AreEqual(Verdict.Compatible, result.Fit);
            Assert.AreEqual(Outcome.Scheduled, result.Status);
            Assert.AreEqual((1430L, 1460L, 5L), result.Slot.Value);
        }

        [Test]
        public void ArrivalClipsNestedAndOverlappingWindowsWithoutChangingInputs()
        {
            var ramp = new[] { new Window("a", 9, 20), new Window("A", 0, 12), new Window("B", 2, 4) };
            var crew = new[] { new Window("Z", 50, 80), new Window("C", 1, 21) };
            var originalRamp = (Window[])ramp.Clone();
            var originalCrew = (Window[])crew.Clone();
            var first = Plan(Feature.Pallets, 8, 12, ramp, crew);
            Assert.AreEqual((8L, 20L, 0L), first.Slot.Value);
            Assert.AreEqual(first, Plan(Feature.Pallets, 8, 12, ramp, crew));
            CollectionAssert.AreEqual(originalRamp, ramp);
            CollectionAssert.AreEqual(originalCrew, crew);
        }

        [Test]
        public void GapForcesWaitForFirstLongEnoughIntersection()
        {
            var ramp = new[] { new Window("B", 11, 40), new Window("A", 0, 10) };
            var crew = new[] { new Window("A", 0, 15), new Window("B", 17, 40) };
            Assert.AreEqual((17L, 28L, 17L), Plan(Feature.Pallets, 0, 11, ramp, crew).Slot.Value);
        }

        [Test]
        public void FragmentsOrContactBetweenResourcesCannotSupplyDuration()
        {
            var split = new[] { new Window("A", 0, 5), new Window("B", 6, 11) };
            Unavailable(0, 6, Open(0, 11), split);
            Unavailable(0, 1, Open(0, 5), Open(5, 10));
            Unavailable(5, 1, Open(0, 5), Open(0, 5));
            Unavailable(0, 1, Array.Empty<Window>(), Open(0, 5));
        }

        private static void Unavailable(long arrival, long duration, Window[] ramp, Window[] crew)
        {
            var result = Plan(Feature.Pallets, arrival, duration, ramp, crew);
            Assert.AreEqual(Outcome.Unavailable, result.Status);
            Assert.IsNull(result.Slot);
        }

        [Test]
        public void MaximumMinuteIsAValidEnd()
        {
            const long max = long.MaxValue;
            var late = Open(max - 1, max);
            Assert.AreEqual((max - 1, max, max - 1), Plan(Feature.Pallets, 0, 1, late, late).Slot.Value);
            Unavailable(0, 2, late, late);
            Invalid(max, 1, late, late);
        }

        [Test]
        public void RejectsMalformedCalendarsEvenAfterAValidSlot()
        {
            var ok = Open(0, 10);
            Invalid(-1, 1, ok, ok);
            Invalid(0, 0, ok, ok);
            Invalid(0, -1, ok, ok);
            Invalid(0, 1, null, ok);
            Invalid(0, 1, ok, null);
            Invalid(0, 1, Open(-1, 2), ok);
            Invalid(0, 1, ok, Open(2, 2));
            Invalid(0, 1, Open(3, 2), ok);
            Invalid(0, 1, ok, new[] { new Window(" ", 0, 2) });
            Invalid(0, 1, new[] { new Window(null, 0, 2) }, ok);
            Invalid(0, 1, ok, new[] { ok[0], new Window("A", 15, 20) });
        }

        private static void Invalid(long arrival, long duration, Window[] ramp, Window[] crew)
        {
            var result = Plan(Feature.Pallets, arrival, duration, ramp, crew);
            Assert.AreEqual(Outcome.InvalidData, result.Status);
            Assert.IsNull(result.Slot);
        }

        [Test]
        public void CargoFitPrecedesValidation()
        {
            Blocked(null, Verdict.Unknown);
            Blocked((Feature)8 | Feature.Pallets, Verdict.Unknown);
            Blocked(Feature.None, Verdict.Incompatible);
            Blocked(Feature.LooseBulk, Verdict.Incompatible);
        }

        private static void Blocked(Feature? declared, Verdict expected)
        {
            var result = Plan(declared, -1, 0, null, null);
            Assert.AreEqual(expected, result.Fit);
            Assert.AreEqual(Outcome.Blocked, result.Status);
            Assert.IsNull(result.Slot);
        }
    }
}
