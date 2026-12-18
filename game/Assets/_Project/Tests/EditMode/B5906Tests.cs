using System;
using Game.Gameplay;
using NUnit.Framework;
using Booking = Game.Gameplay.GlazeDockQueue.Booking;
using Feature = Game.Gameplay.CargoFit.Feature;
using Verdict = Game.Gameplay.CargoFit.Verdict;

namespace Game.Tests.EditMode
{
    // All simulation examples are WORKING_VALUE.
    public class B5906Tests
    {
        private static void Check(GlazeDockQueue.Event actual, string id, long at, long? finish, long wait)
        {
            Assert.AreEqual(id, actual.Id);
            Assert.AreEqual(at, actual.Decision);
            Assert.AreEqual(finish, actual.Finish);
            Assert.AreEqual(wait, actual.Wait);
        }

        [Test]
        public void BusyDockRejectsLateBookingsWithoutAdvancingTime()
        {
            var result = GlazeDockQueue.Plan(Feature.Pallets | Feature.Refrigeration, new[]
            {
                new Booking("later", 0, 0, 20, 2),
                new Booking("busy", 0, 0, 10, 6),
                new Booking("expired", 1, 0, 6, 1),
                new Booking("short", 2, 0, 7, 2),
                new Booking("exact", 3, 0, 9, 3)
            });
            Assert.AreEqual(Verdict.Compatible, result.Status);
            Assert.AreEqual(5, result.Schedule.Count);
            Check(result.Schedule[0], "busy", 0, 6, 0);
            Check(result.Schedule[1], "expired", 6, null, 5);
            Check(result.Schedule[2], "short", 6, null, 4);
            Check(result.Schedule[3], "exact", 6, 9, 3);
            Check(result.Schedule[4], "later", 9, 11, 9);
        }

        [Test]
        public void IdleDockWaitsForArrivalAndOpeningAcrossMidnight()
        {
            var events = GlazeDockQueue.Plan(Feature.Pallets, new[]
            {
                new Booking("early", 1430, 1450, 1452, 2),
                new Booking("first", 1439, 1400, 1441, 2),
                new Booking("late", 1460, 1440, 1459, 1)
            }).Schedule;
            Check(events[0], "first", 1439, 1441, 0);
            Check(events[1], "early", 1450, 1452, 20);
            Check(events[2], "late", 1460, null, 0);
        }

        [Test]
        public void OrdinalTieIsRepeatableAndLeavesInputUntouched()
        {
            var input = new[] { new Booking("a", 0, 0, 4, 1), new Booking("Z", 0, 0, 4, 2) };
            var original = (Booking[])input.Clone();
            for (int i = 0; i < 2; i++)
            {
                var events = GlazeDockQueue.Plan(Feature.Pallets, input).Schedule;
                Check(events[0], "Z", 0, 2, 0);
                Check(events[1], "a", 2, 3, 2);
                Assert.AreEqual(original[0], input[0]);
                Assert.AreEqual(original[1], input[1]);
            }
        }

        [Test]
        public void FitPrecedesValidation()
        {
            var unknown = GlazeDockQueue.Plan(null, null);
            Assert.AreEqual(Verdict.Unknown, unknown.Status);
            Assert.IsNull(unknown.Schedule);
            var unsupported = GlazeDockQueue.Plan((Feature)9, null);
            Assert.AreEqual(Verdict.Unknown, unsupported.Status);
            Assert.IsNull(unsupported.Schedule);
            var incompatible = GlazeDockQueue.Plan(Feature.None, null);
            Assert.AreEqual(Verdict.Incompatible, incompatible.Status);
            Assert.IsNull(incompatible.Schedule);
        }

        [Test]
        public void InvalidDefinitionsAreErrors()
        {
            Assert.Throws<ArgumentNullException>(() => GlazeDockQueue.Plan(Feature.Pallets, null));
            Assert.AreEqual(0, GlazeDockQueue.Plan(Feature.Pallets, Array.Empty<Booking>()).Schedule.Count);
            foreach (string id in new[] { null, "", " " })
                Assert.Throws<ArgumentException>(() => GlazeDockQueue.Plan(Feature.Pallets,
                    new[] { new Booking(id, 0, 0, 1, 1) }));
            Assert.Throws<ArgumentException>(() => GlazeDockQueue.Plan(Feature.Pallets,
                new[] { new Booking("A", 0, 0, 1, 1), new Booking("A", 2, 2, 3, 1) }));
            foreach (var invalid in new[]
            {
                new Booking("A", -1, 0, 1, 1), new Booking("A", 0, -1, 1, 1),
                new Booking("A", 0, 1, 1, 1), new Booking("A", 0, 2, 1, 1),
                new Booking("A", 0, 0, 1, 0), new Booking("A", 0, 0, 1, -1)
            })
                Assert.Throws<ArgumentOutOfRangeException>(() =>
                    GlazeDockQueue.Plan(Feature.Pallets, new[] { invalid }));
        }

        [Test]
        public void ImpossibleFinishCannotWrapAround()
        {
            const long end = long.MaxValue;
            var events = GlazeDockQueue.Plan(Feature.Pallets, new[]
            {
                new Booking("A", end - 1, 0, end, 2),
                new Booking("B", 0, end - 1, end, 1)
            }).Schedule;
            Check(events[0], "A", end - 1, null, 0);
            Check(events[1], "B", end - 1, end, end - 1);
        }
    }
}
