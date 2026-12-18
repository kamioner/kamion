using NUnit.Framework;
using Game.Gameplay;
using Feature = Game.Gameplay.CargoFit.Feature;
using Status = Game.Gameplay.ExhibitEscort.Status;
using Window = Game.Gameplay.ExhibitEscort.Window;

// WORKING_VALUE: all schedules, arrivals and durations are test fixtures.
namespace Game.Tests.EditMode
{
    public class B2907Tests
    {
        private const long M = long.MaxValue;

        [Test]
        public void MergesBothSchedules()
        {
            var result = ExhibitEscort.Find(Feature.Pallets, 15, 25,
                new[] { new Window(30, 50), new Window(10, 30), new Window(11, 12) }, new[] { new Window(20, 40), new Window(0, 20) });
            Assert.That(result.Outcome, Is.EqualTo(Status.Found));
            Assert.That(result.Unloading?.Start, Is.EqualTo((long)(15)));
            Assert.That(result.Unloading?.End, Is.EqualTo((long)(40)));
        }

        [Test]
        public void MinuteGap()
        {
            var result = ExhibitEscort.Find(Feature.Pallets, 0, 20,
                new[] { new Window(0, 10), new Window(11, 21) }, new[] { new Window(0, 21) });
            Assert.That(result.Outcome, Is.EqualTo(Status.NoWindow));
            Assert.That(result.Unloading, Is.Null);
        }

        [Test]
        public void SkipsShortOverlap()
        {
            var result = ExhibitEscort.Find(Feature.Pallets, 5, 10,
                new[] { new Window(0, 10), new Window(11, 35) }, new[] { new Window(0, 20), new Window(22, 40) });
            Assert.That(result.Outcome, Is.EqualTo(Status.Found));
            Assert.That(result.Unloading?.Start, Is.EqualTo((long)(22)));
            Assert.That(result.Unloading?.End, Is.EqualTo((long)(32)));
        }

        [Test]
        public void TouchAcrossParties()
        {
            var result = ExhibitEscort.Find(Feature.Pallets, 0, 1,
                new[] { new Window(0, 10) }, new[] { new Window(10, 20) });
            Assert.That(result.Outcome, Is.EqualTo(Status.NoWindow));
            Assert.That(result.Unloading, Is.Null);
        }

        [Test]
        public void Empty()
        {
            var result = ExhibitEscort.Find(Feature.Pallets, 0, 1,
                System.Array.Empty<Window>(), new[] { new Window(0, 1) });
            Assert.That(result.Outcome, Is.EqualTo(Status.NoWindow));
            Assert.That(result.Unloading, Is.Null);
        }

        [Test]
        public void InvalidLateShift()
        {
            var result = ExhibitEscort.Find(Feature.Pallets, 0, 1,
                new[] { new Window(0, 1) }, new[] { new Window(0, 1), new Window(9, 9) });
            Assert.That(result.Outcome, Is.EqualTo(Status.InvalidInput));
            Assert.That(result.Unloading, Is.Null);
        }

        [Test]
        public void MissingSchedule()
        {
            var result = ExhibitEscort.Find(Feature.Pallets, 0, 1,
                null, new[] { new Window(0, 1) });
            Assert.That(result.Outcome, Is.EqualTo(Status.InvalidInput));
            Assert.That(result.Unloading, Is.Null);
        }

        [Test]
        public void ZeroDuration()
        {
            var result = ExhibitEscort.Find(Feature.Pallets, 0, 0,
                new[] { new Window(0, 1) }, new[] { new Window(0, 1) });
            Assert.That(result.Outcome, Is.EqualTo(Status.InvalidInput));
            Assert.That(result.Unloading, Is.Null);
        }

        [Test]
        public void NegativeStart()
        {
            var result = ExhibitEscort.Find(Feature.Pallets, 0, 1,
                new[] { new Window(-1, 2) }, new[] { new Window(0, 1) });
            Assert.That(result.Outcome, Is.EqualTo(Status.InvalidInput));
            Assert.That(result.Unloading, Is.Null);
        }

        [Test]
        public void UnknownFirst()
        {
            var result = ExhibitEscort.Find(null, -1, 0,
                null, null);
            Assert.That(result.Outcome, Is.EqualTo(Status.Unknown));
            Assert.That(result.Unloading, Is.Null);
        }

        [Test]
        public void IncompatibleFirst()
        {
            var result = ExhibitEscort.Find(Feature.None, -1, 0,
                null, null);
            Assert.That(result.Outcome, Is.EqualTo(Status.Incompatible));
            Assert.That(result.Unloading, Is.Null);
        }

        [Test]
        public void Overflow()
        {
            var result = ExhibitEscort.Find(Feature.Pallets, M, 1,
                new[] { new Window(0, M) }, new[] { new Window(0, M) });
            Assert.That(result.Outcome, Is.EqualTo(Status.InvalidInput));
            Assert.That(result.Unloading, Is.Null);
        }

        [Test]
        public void ExactLimit()
        {
            var result = ExhibitEscort.Find(Feature.Pallets, M-1, 1,
                new[] { new Window(0, M) }, new[] { new Window(0, M) });
            Assert.That(result.Outcome, Is.EqualTo(Status.Found));
            Assert.That(result.Unloading?.Start, Is.EqualTo((long)(M-1)));
            Assert.That(result.Unloading?.End, Is.EqualTo((long)(M)));
        }

        [Test]
        public void LateShift()
        {
            var result = ExhibitEscort.Find(Feature.Pallets, 0, 2,
                new[] { new Window(M-1, M) }, new[] { new Window(0, M) });
            Assert.That(result.Outcome, Is.EqualTo(Status.NoWindow));
            Assert.That(result.Unloading, Is.Null);
        }
    }
}
