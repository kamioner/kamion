using System;
using System.Linq;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.PaneRescueHold;
using static Game.Gameplay.PaneRescueHold.Kind;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic trip logs.
    public sealed class B7910Tests
    {
        private const CargoFit.Feature Rack = CargoFit.Feature.Pallets;

        private static Result Run(params Entry[] log) => Replay(Rack, log).Result;

        [Test]
        public void InspectionClearsOnlyItsCrateAndAllowsRetry()
        {
            var r = Run(new Entry(Load, "A"), new Entry(Load, "B"), new Entry(Alarm),
                new Entry(Issue, "A"), new Entry(InspectionPassed, "A"), new Entry(Issue, "A"),
                new Entry(Issue, "B"));
            Assert.AreEqual(Outcome.Blocked, r.Outcomes[3]);
            Assert.AreEqual(Outcome.Applied, r.Outcomes[5]);
            Assert.AreEqual(State.Issued, r.Crates["A"]);
            Assert.AreEqual(Outcome.Blocked, r.Outcomes[6]);
            Assert.AreEqual(State.Held, r.Crates["B"]);
        }

        [Test]
        public void LaterLoadIsClear()
        {
            var r = Run(new Entry(Load, "A"), new Entry(Alarm), new Entry(Load, "B"));
            Assert.AreEqual(State.Held, r.Crates["A"]);
            Assert.AreEqual(State.Ready, r.Crates["B"]);
        }

        [Test]
        public void SecondAlarmRevokesClearance()
        {
            var r = Run(new Entry(Load, "A"), new Entry(Alarm), new Entry(InspectionPassed, "A"),
                new Entry(Alarm), new Entry(Issue, "A"));
            Assert.AreEqual(Outcome.Blocked, r.Outcomes[4]);
            Assert.AreEqual(State.Held, r.Crates["A"]);
        }

        [Test]
        public void FailedInspectionKeepsHold()
        {
            var r = Run(new Entry(Load, "A"), new Entry(Alarm), new Entry(InspectionFailed, "A"),
                new Entry(Issue, "A"));
            Assert.AreEqual(Outcome.Blocked, r.Outcomes[3]);
            Assert.AreEqual(State.Held, r.Crates["A"]);
        }

        [Test]
        public void IssuedCrateCannotReturnOrBeIssuedTwice()
        {
            var r = Run(new Entry(Load, "A"), new Entry(Issue, "A"), new Entry(Issue, "A"),
                new Entry(Alarm), new Entry(InspectionPassed, "A"));
            Assert.AreEqual(Outcome.Applied, r.Outcomes[1]);
            Assert.AreEqual(Outcome.NotOnBoard, r.Outcomes[2]);
            Assert.AreEqual(Outcome.NotOnBoard, r.Outcomes[4]);
            Assert.AreEqual(State.Issued, r.Crates["A"]);
        }

        [Test]
        public void MissingCrateIsNotCreated()
        {
            var r = Run(new Entry(Alarm), new Entry(Issue, "X"), new Entry(InspectionPassed, "X"));
            Assert.AreEqual(Outcome.NotOnBoard, r.Outcomes[1]);
            Assert.AreEqual(Outcome.NotOnBoard, r.Outcomes[2]);
            Assert.AreEqual(0, r.Crates.Count);
        }

        [Test]
        public void FitPrecedesValidation()
        {
            var unknown = Replay(null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Status);
            Assert.IsNull(unknown.Result);
            var bits = Replay((CargoFit.Feature)int.MaxValue, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, bits.Status);
            Assert.IsNull(bits.Result);
            var missing = Replay(CargoFit.Feature.None, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, missing.Status);
            Assert.IsNull(missing.Result);
            var ok = Replay(Rack | CargoFit.Feature.Refrigeration, Array.Empty<Entry>());
            Assert.AreEqual(CargoFit.Verdict.Compatible, ok.Status);
            Assert.AreEqual(0, ok.Result.Outcomes.Count);
        }

        [Test]
        public void BadDataRejectsWholeLog()
        {
            Assert.Throws<ArgumentNullException>(() => Replay(Rack, null));
            Assert.Throws<ArgumentException>(() => Run(new Entry(Load)));
            Assert.Throws<ArgumentException>(() => Run(new Entry(Issue, " ")));
            Assert.Throws<ArgumentException>(() => Run(new Entry(InspectionPassed, " A")));
            Assert.Throws<ArgumentException>(() => Run(new Entry(Alarm, "A")));
            Assert.Throws<ArgumentException>(() => Run(new Entry((Kind)int.MaxValue, "A")));
            Assert.Throws<ArgumentException>(() => Run(new Entry((Kind)int.MinValue, "A")));
            Assert.Throws<ArgumentException>(() => Run(new Entry(Load, "A"), new Entry(Load, "A")));
            Assert.Throws<ArgumentException>(() => Run(new Entry(Load, "A"), new Entry(Issue, "A"), new Entry(Load, "A")));
        }

        [Test]
        public void RepeatableOrdinalAndNonMutating()
        {
            var log = new[] { new Entry(Load, "a"), new Entry(Alarm), new Entry(Load, "A") };
            var copy = log.ToArray();
            var first = Run(log);
            var second = Run(log);
            Assert.IsTrue(copy.SequenceEqual(log));
            Assert.IsTrue(first.Crates.Keys.SequenceEqual(new[] { "A", "a" }));
            Assert.IsTrue(first.Crates.SequenceEqual(second.Crates));
            Assert.IsTrue(first.Outcomes.SequenceEqual(second.Outcomes));
        }
    }
}
