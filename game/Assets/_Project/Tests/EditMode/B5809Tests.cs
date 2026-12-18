using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.SeedlingCrewSlot;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic schedules in absolute simulation minutes.
    public class B5809Tests
    {
        private const CargoFit.Feature Load = CargoFit.Feature.Pallets;
        private static Window[] Hours => new[] { new Window(0, 100) };
        private static Crew Team(string id, params Window[] shifts) => new Crew(id, shifts);

        [Test]
        public void EarliestContinuousSlotIsRepeatableAndPreservesInputs()
        {
            var hours = new[] { new Window(1450, 1460), new Window(1435, 1450), new Window(1400, 1420) };
            var shifts = new[] { new Window(1440, 1455), new Window(1430, 1440), new Window(1431, 1438) };
            var crews = new[] { Team("a", new Window(1435, 1460)), Team("Z", shifts), Team("A", new Window(1436, 1460)) };
            for (int i = 0; i < 2; i++)
            {
                var r = Find(Load | CargoFit.Feature.LooseBulk, 1410, 20, hours, crews);
                Assert.That(r.Fit, Is.EqualTo(CargoFit.Verdict.Compatible));
                Assert.That(r.Status, Is.EqualTo(Outcome.Found));
                Assert.That(r.Booking.Value.CrewId, Is.EqualTo("Z"));
                Assert.That(r.Booking.Value.Start, Is.EqualTo(1435));
                Assert.That(r.Booking.Value.End, Is.EqualTo(1455));
                Assert.That(r.Booking.Value.WaitMinutes, Is.EqualTo(25));
            }
            Assert.That(hours[0].From, Is.EqualTo(1450));
            Assert.That(shifts[0].From, Is.EqualTo(1440));
            Assert.That(crews[0].Id, Is.EqualTo("a"));
        }

        [TestCase(80, 20, true)]
        [TestCase(81, 20, false)]
        [TestCase(100, 1, false)]
        [TestCase(0, 100, true)]
        public void ArrivalAndClosingBoundary(long arrival, long duration, bool fits)
        {
            var r = Find(Load, arrival, duration, Hours, new[] { Team("A", Hours) });
            Assert.That(r.Status, Is.EqualTo(fits ? Outcome.Found : Outcome.Unavailable));
            Assert.That(r.Booking?.Start, Is.EqualTo(fits ? (long?)arrival : null));
        }

        [Test]
        public void DoesNotBridgeBreaksOrChangeCrew()
        {
            var a = Team("A", new Window(0, 10), new Window(11, 20));
            var b = Team("B", new Window(10, 20));
            var r = Find(Load, 0, 11, Hours, new[] { a, b });
            Assert.That(r.Status, Is.EqualTo(Outcome.Unavailable));
            Assert.That(r.Booking, Is.Null);
            var gap = new[] { new Window(0, 10), new Window(11, 20) };
            Assert.That(Find(Load, 0, 11, gap, new[] { Team("A", Hours) }).Status, Is.EqualTo(Outcome.Unavailable));
            Assert.That(Find(Load, 0, 1, Hours, new Crew[0]).Status, Is.EqualTo(Outcome.Unavailable));
        }

        [Test]
        public void LatestRepresentableEnd()
        {
            var hours = new[] { new Window(long.MaxValue - 1, long.MaxValue) };
            var r = Find(Load, 0, 1, hours, new[] { Team("A", hours) });
            Assert.That(r.Booking.Value.End, Is.EqualTo(long.MaxValue));
            Assert.That(r.Booking.Value.WaitMinutes, Is.EqualTo(long.MaxValue - 1));
        }

        [TestCase(null, CargoFit.Verdict.Unknown)]
        [TestCase(9, CargoFit.Verdict.Unknown)]
        [TestCase(0, CargoFit.Verdict.Incompatible)]
        [TestCase(2, CargoFit.Verdict.Incompatible)]
        public void RejectsLoadBeforeValidation(int? flags, CargoFit.Verdict expected)
        {
            var r = Find((CargoFit.Feature?)flags, -1, 0, null, null);
            Assert.That(r.Fit, Is.EqualTo(expected));
            Assert.That(r.Status, Is.Null);
            Assert.That(r.Booking, Is.Null);
        }

        [TestCase(-1L, 1L)]
        [TestCase(0L, 0L)]
        [TestCase(0L, -1L)]
        [TestCase(long.MaxValue, 1L)]
        public void InvalidTime(long arrival, long duration)
        {
            var r = Find(Load, arrival, duration, Hours, new[] { Team("A", Hours) });
            Assert.That(r.Status, Is.EqualTo(Outcome.InvalidData));
            Assert.That(r.Booking, Is.Null);
        }

        [Test]
        public void RejectsMalformedDefinitionsEvenAfterFindingASlot()
        {
            var a = Team("A", Hours);
            var w = Hours[0];
            foreach (var bad in new[] { Team(null, w), Team(" ", w), a, Team("B", null),
                Team("B", w, w), Team("B", new Window(-1, 2)), Team("B", new Window(2, 2)),
                Team("B", new Window(3, 2)) })
            {
                var r = Find(Load, 0, 1, Hours, new[] { a, bad });
                Assert.That(r.Status, Is.EqualTo(Outcome.InvalidData));
                Assert.That(r.Booking, Is.Null);
            }
            Assert.That(Find(Load, 0, 1, null, new[] { a }).Status, Is.EqualTo(Outcome.InvalidData));
            Assert.That(Find(Load, 0, 1, Hours, null).Status, Is.EqualTo(Outcome.InvalidData));
            Assert.That(Find(Load, 0, 1, new[] { w, w }, new[] { a }).Status, Is.EqualTo(Outcome.InvalidData));
        }
    }
}
