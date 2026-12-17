using Game.Gameplay;
using static Game.Gameplay.FerryHold;
using Feature = Game.Gameplay.CargoFit.Feature;
using Verdict = Game.Gameplay.CargoFit.Verdict;

// WORKING_VALUE
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    public class B2207Tests
    {
        private const Feature P = Feature.Pallets;

        [Test]
        public void Before()
        {
            var result = Evaluate(P, P, 20, 10, new[] { new Event("b", 19, Kind.Confirm), new Event("a", 10, Kind.Create) });
            Assert.That(result.Fit, Is.EqualTo(Verdict.Compatible));
            Assert.That(result.Issue, Is.EqualTo(Error.None));
            Assert.That(result.Status, Is.EqualTo(State.Confirmed));
            Assert.That(result.Deadline, Is.EqualTo(20L));
            Assert.That(result.RemainingMinutes, Is.Null);
        }

        [Test]
        public void AtLimit()
        {
            var result = Evaluate(P, P, 20, 10, new[] { new Event("b", 20, Kind.Confirm), new Event("a", 10, Kind.Create) });
            Assert.That(result.Fit, Is.EqualTo(Verdict.Compatible));
            Assert.That(result.Issue, Is.EqualTo(Error.None));
            Assert.That(result.Status, Is.EqualTo(State.Expired));
            Assert.That(result.Deadline, Is.EqualTo(20L));
            Assert.That(result.RemainingMinutes, Is.Null);
        }

        [Test]
        public void Cancelled()
        {
            var result = Evaluate(P, P, 25, 10, new[] { new Event("b", 19, Kind.Confirm), new Event("a", 10, Kind.Create), new Event("c", 21, Kind.Cancel), new Event("d", 22, Kind.Create) });
            Assert.That(result.Fit, Is.EqualTo(Verdict.Compatible));
            Assert.That(result.Issue, Is.EqualTo(Error.None));
            Assert.That(result.Status, Is.EqualTo(State.Cancelled));
            Assert.That(result.Deadline, Is.EqualTo(20L));
            Assert.That(result.RemainingMinutes, Is.Null);
        }

        [Test]
        public void Pending()
        {
            var result = Evaluate(P, P, 18, 10, new[] { new Event("b", 19, Kind.Confirm), new Event("a", 10, Kind.Create) });
            Assert.That(result.Fit, Is.EqualTo(Verdict.Compatible));
            Assert.That(result.Issue, Is.EqualTo(Error.None));
            Assert.That(result.Status, Is.EqualTo(State.Held));
            Assert.That(result.Deadline, Is.EqualTo(20L));
            Assert.That(result.RemainingMinutes, Is.EqualTo(2L));
        }

        [Test]
        public void NoConfirmation()
        {
            var result = Evaluate(P, P, 20, 10, new[] { new Event("a", 10, Kind.Create) });
            Assert.That(result.Fit, Is.EqualTo(Verdict.Compatible));
            Assert.That(result.Issue, Is.EqualTo(Error.None));
            Assert.That(result.Status, Is.EqualTo(State.Expired));
            Assert.That(result.Deadline, Is.EqualTo(20L));
            Assert.That(result.RemainingMinutes, Is.Null);
        }

        [Test]
        public void Future()
        {
            var result = Evaluate(P, P, 9, 10, new[] { new Event("a", 10, Kind.Create) });
            Assert.That(result.Fit, Is.EqualTo(Verdict.Compatible));
            Assert.That(result.Issue, Is.EqualTo(Error.None));
            Assert.That(result.Status, Is.EqualTo(State.NotCreated));
            Assert.That(result.Deadline, Is.Null);
            Assert.That(result.RemainingMinutes, Is.Null);
        }

        [Test]
        public void Ordinal()
        {
            var result = Evaluate(P, P, 10, 10, new[] { new Event("b", 10, Kind.Confirm), new Event("a", 10, Kind.Create) });
            Assert.That(result.Fit, Is.EqualTo(Verdict.Compatible));
            Assert.That(result.Issue, Is.EqualTo(Error.None));
            Assert.That(result.Status, Is.EqualTo(State.Confirmed));
            Assert.That(result.Deadline, Is.EqualTo(20L));
            Assert.That(result.RemainingMinutes, Is.Null);
        }

        [Test]
        public void Missing()
        {
            var result = Evaluate(P, null, 10, 10, new[] { new Event("a", 10, Kind.Create) });
            Assert.That(result.Fit, Is.EqualTo(Verdict.Unknown));
            Assert.That(result.Issue, Is.EqualTo(Error.None));
            Assert.That(result.Status, Is.Null);
            Assert.That(result.Deadline, Is.Null);
            Assert.That(result.RemainingMinutes, Is.Null);
        }

        [Test]
        public void Empty()
        {
            var result = Evaluate(P, Feature.None, 10, 10, new[] { new Event("a", 10, Kind.Create) });
            Assert.That(result.Fit, Is.EqualTo(Verdict.Incompatible));
            Assert.That(result.Issue, Is.EqualTo(Error.None));
            Assert.That(result.Status, Is.Null);
            Assert.That(result.Deadline, Is.Null);
            Assert.That(result.RemainingMinutes, Is.Null);
        }

        [Test]
        public void Zero()
        {
            var result = Evaluate(P, P, 10, 0, new[] { new Event("a", 10, Kind.Create) });
            Assert.That(result.Fit, Is.EqualTo(Verdict.Compatible));
            Assert.That(result.Issue, Is.EqualTo(Error.None));
            Assert.That(result.Status, Is.EqualTo(State.Expired));
            Assert.That(result.Deadline, Is.EqualTo(10L));
            Assert.That(result.RemainingMinutes, Is.Null);
        }

        [Test]
        public void NoDuration()
        {
            var result = Evaluate(P, P, 10, null, new[] { new Event("a", 10, Kind.Create) });
            Assert.That(result.Fit, Is.EqualTo(Verdict.Compatible));
            Assert.That(result.Issue, Is.EqualTo(Error.MissingData));
            Assert.That(result.Status, Is.Null);
            Assert.That(result.Deadline, Is.Null);
            Assert.That(result.RemainingMinutes, Is.Null);
        }

        [Test]
        public void Negative()
        {
            var result = Evaluate(P, P, 10, -1, new[] { new Event("a", 10, Kind.Create) });
            Assert.That(result.Fit, Is.EqualTo(Verdict.Compatible));
            Assert.That(result.Issue, Is.EqualTo(Error.InvalidRange));
            Assert.That(result.Status, Is.Null);
            Assert.That(result.Deadline, Is.Null);
            Assert.That(result.RemainingMinutes, Is.Null);
        }

        [Test]
        public void Overflow()
        {
            var result = Evaluate(P, P, 10, long.MaxValue, new[] { new Event("a", 10, Kind.Create) });
            Assert.That(result.Fit, Is.EqualTo(Verdict.Compatible));
            Assert.That(result.Issue, Is.EqualTo(Error.Overflow));
            Assert.That(result.Status, Is.Null);
            Assert.That(result.Deadline, Is.Null);
            Assert.That(result.RemainingMinutes, Is.Null);
        }

        [Test]
        public void Duplicate()
        {
            var result = Evaluate(P, P, 10, 10, new[] { new Event("a", 10, Kind.Create), new Event("a", 10, Kind.Confirm) });
            Assert.That(result.Fit, Is.EqualTo(Verdict.Compatible));
            Assert.That(result.Issue, Is.EqualTo(Error.InvalidHistory));
            Assert.That(result.Status, Is.Null);
            Assert.That(result.Deadline, Is.Null);
            Assert.That(result.RemainingMinutes, Is.Null);
        }
    }
}
