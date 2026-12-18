using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.FossilTourSeals;
using static Game.Gameplay.FossilTourSeals.ActionKind;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic crate IDs and seal numbers.
    public class B6109Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        static (string, string)[] Dispatch() => new[] { ("a", "02"), ("Z", "01") };

        static Result Run(params (string, ActionKind, string, string)[] events)
            => Replay(Pallets, Dispatch(), events).Operation;

        [Test]
        public void ReplayIsRepeatableAndLeavesInputsIntact()
        {
            var crates = Dispatch();
            var events = new[] { ("Z", Inspect, "01", (string)null), ("Z", Replace, "01", "1"),
                ("Z", Inspect, "1", null), ("Z", Replace, "1", "03") };
            var original = events.Clone();
            for (int pass = 0; pass < 2; pass++)
            {
                var result = Replay(Pallets | CargoFit.Feature.LooseBulk, crates, events);
                Assert.That(result.Fit, Is.EqualTo(CargoFit.Verdict.Compatible));
                Assert.That(result.Operation.Status, Is.EqualTo(Outcome.Complete));
                Assert.That(result.Operation.Position, Is.EqualTo(4));
                Assert.That(result.Operation.Current.Keys, Is.EqualTo(new[] { "Z", "a" }));
                Assert.That(result.Operation.Current["Z"], Is.EqualTo("03"));
                Assert.That(result.Operation.Current["a"], Is.EqualTo("02"));
            }
            Assert.That(crates, Is.EqualTo(Dispatch()));
            Assert.That(events, Is.EqualTo(original));
        }

        [Test]
        public void EmptyLogKeepsDispatch()
        {
            var result = Run();
            Assert.That(result.Status, Is.EqualTo(Outcome.Complete));
            Assert.That(result.Position, Is.Zero);
            Assert.That(result.Current["Z"], Is.EqualTo("01"));
        }

        [TestCase(Inspect, null)]
        [TestCase(Replace, "04")]
        public void StaleNumberStopsBeforeLaterEvents(ActionKind kind, string next)
        {
            var result = Run(("Z", Replace, "01", "03"), ("Z", kind, "01", next),
                ("a", Replace, "02", "05"), (null, Inspect, null, null));
            Assert.That(result.Status, Is.EqualTo(Outcome.NumberMismatch));
            Assert.That(result.Position, Is.EqualTo(1));
            Assert.That(result.Current["Z"], Is.EqualTo("03"));
            Assert.That(result.Current["a"], Is.EqualTo("02"));
        }

        [TestCase("01")]
        [TestCase("02")]
        [TestCase("03")]
        [TestCase("04")]
        public void RejectsActiveAndRetiredNumbersAcrossCrates(string candidate)
        {
            var result = Run(("Z", Replace, "01", "03"), ("Z", Replace, "03", "04"),
                ("a", Replace, "02", candidate));
            Assert.That(result.Status, Is.EqualTo(Outcome.NumberReused));
            Assert.That(result.Position, Is.EqualTo(2));
            Assert.That(result.Current["Z"], Is.EqualTo("04"));
            Assert.That(result.Current["a"], Is.EqualTo("02"));
        }

        [TestCase(null, Inspect, "01", null)]
        [TestCase("z", Inspect, "01", null)]
        [TestCase("Z", Inspect, " ", null)]
        [TestCase("Z", Inspect, "01", "02")]
        [TestCase("Z", Replace, "01", null)]
        [TestCase("Z", Replace, "01", " ")]
        [TestCase("Z", (ActionKind)99, "01", null)]
        public void InvalidEvent(string id, ActionKind kind, string oldNumber, string next)
        {
            var result = Run((id, kind, oldNumber, next));
            Assert.That(result.Status, Is.EqualTo(Outcome.InvalidData));
            Assert.That(result.Position, Is.Zero);
            Assert.That(result.Current["Z"], Is.EqualTo("01"));
        }

        [TestCase("Z", "03")]
        [TestCase("B", "01")]
        [TestCase(" ", "03")]
        [TestCase("B", null)]
        public void InvalidDispatch(string id, string number)
        {
            var result = Replay(Pallets, new[] { ("Z", "01"), (id, number) },
                new (string, ActionKind, string, string)[0]).Operation;
            Assert.That(result.Status, Is.EqualTo(Outcome.InvalidData));
            Assert.That(result.Current, Is.Null);
        }

        [Test]
        public void MissingInputs()
        {
            var empty = new (string, ActionKind, string, string)[0];
            Assert.That(Replay(Pallets, null, empty).Operation.Status, Is.EqualTo(Outcome.InvalidData));
            Assert.That(Replay(Pallets, new (string, string)[0], empty).Operation.Status, Is.EqualTo(Outcome.InvalidData));
            Assert.That(Replay(Pallets, Dispatch(), null).Operation.Status, Is.EqualTo(Outcome.InvalidData));
        }

        [TestCase(null, CargoFit.Verdict.Unknown)]
        [TestCase((CargoFit.Feature)9, CargoFit.Verdict.Unknown)]
        [TestCase(CargoFit.Feature.None, CargoFit.Verdict.Incompatible)]
        [TestCase(CargoFit.Feature.Refrigeration, CargoFit.Verdict.Incompatible)]
        public void GatePrecedesValidation(CargoFit.Feature? declared, CargoFit.Verdict expected)
        {
            var result = Replay(declared, null, null);
            Assert.That(result.Fit, Is.EqualTo(expected));
            Assert.That(result.Operation, Is.Null);
        }
    }
}
