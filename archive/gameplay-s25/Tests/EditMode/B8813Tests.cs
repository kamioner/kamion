using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.ReliefMapLoad;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: fictional masses in grams.
    public class B8813Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        static readonly string[] None = Array.Empty<string>();
        static readonly (string, long)[] Empty = Array.Empty<(string, long)>();

        [Test]
        public void FullTruckUnloadsBeforeReturnsAndCanRepeat()
        {
            var initial = new[] { ("A", 60L), ("a", 40L) };
            var unload = new[] { "A" };
            var returns = new[] { ("K", 60L) };
            var stops = new[] {
                new Stop("S", unload, returns),
                new Stop("s", new[] { "K", "a" }, Empty)
            };
            for (int i = 0; i < 2; i++)
            {
                var r = Evaluate(Pallets, 100, initial, stops);
                Assert.AreEqual(CargoFit.Verdict.Compatible, r.Fit);
                Assert.AreEqual(Outcome.Feasible, r.Status);
                Assert.AreEqual(null, r.FirstExcess);
                Assert.AreEqual(100L, r.MaximumGrams);
                Assert.AreEqual(5, r.Readings.Count);
                Assert.AreEqual(100L, r.Readings[0].Grams);
                Assert.AreEqual(Phase.AfterUnload, r.Readings[1].Stage);
                Assert.AreEqual(40L, r.Readings[1].Grams);
                Assert.AreEqual(100L, r.Readings[2].Grams);
                Assert.AreEqual(0L, r.Readings[3].Grams);
                Assert.AreEqual(0L, r.Readings[4].Grams);
            }
            Assert.AreEqual(("A", 60L), initial[0]);
            Assert.AreEqual("A", unload[0]);
            Assert.AreEqual(("K", 60L), returns[0]);
        }

        [Test]
        public void DepartureExcessSurvivesUnload()
        {
            var r = Evaluate(Pallets, 99, new[] { ("A", 100L) },
                new[] { new Stop("S", new[] { "A" }, Empty) });
            Assert.AreEqual(Outcome.OverLimit, r.Status);
            Assert.AreEqual(Phase.Start, r.FirstExcess.Value.Stage);
            Assert.AreEqual(100L, r.MaximumGrams);
            Assert.AreEqual(0L, r.Readings[2].Grams);
        }

        [Test]
        public void FirstExcessPrecedesMaximum()
        {
            var r = Evaluate(Pallets, 10, Empty, new[] {
                new Stop("Z", None, new[] { ("K", 11L) }),
                new Stop("A", None, new[] { ("L", 5L) })
            });
            Assert.AreEqual(Outcome.OverLimit, r.Status);
            Assert.AreEqual("Z", r.FirstExcess.Value.StopId);
            Assert.AreEqual(Phase.AfterReturns, r.FirstExcess.Value.Stage);
            Assert.AreEqual(11L, r.FirstExcess.Value.Grams);
            Assert.AreEqual(16L, r.MaximumGrams);
        }

        [Test]
        public void FitPrecedesValidation()
        {
            var unknown = Evaluate(null, -1, null, null);
            var incompatible = Evaluate(CargoFit.Feature.None, -1, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Fit);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatible.Fit);
            foreach (var r in new[] { unknown, incompatible })
            {
                Assert.AreEqual(Outcome.Blocked, r.Status);
                Assert.AreEqual(0, r.Readings.Count);
                Assert.AreEqual(null, r.MaximumGrams);
            }
        }

        static void Invalid(Result r)
        {
            Assert.AreEqual(Outcome.InvalidData, r.Status);
            Assert.AreEqual(0, r.Readings.Count);
            Assert.AreEqual(null, r.FirstExcess);
            Assert.AreEqual(null, r.MaximumGrams);
        }

        [Test]
        public void RejectsInvalidReferencesAndDuplicateIds()
        {
            var load = new[] { ("A", 2L) };
            var drop = new Stop("S", new[] { "A" }, Empty);
            Invalid(Evaluate(Pallets, 1, load, new[] { drop, new Stop("T", drop.Unload, Empty) }));
            Invalid(Evaluate(Pallets, 1, load, new[] { new Stop("S", None, load) }));
            Invalid(Evaluate(Pallets, 1, load, new[] { drop, new Stop("S", None, Empty) }));
            Invalid(Evaluate(Pallets, 1, load, new[] { new Stop("S", null, Empty) }));
            Invalid(Evaluate(Pallets, 1, new[] { (" ", 1L) }, Array.Empty<Stop>()));
            Invalid(Evaluate(Pallets, 1, null, null));
        }

        [Test]
        public void ValidatesMassAndOverflow()
        {
            var stops = Array.Empty<Stop>();
            var full = new[] { ("A", long.MaxValue) };
            Assert.AreEqual(Outcome.Feasible, Evaluate(Pallets, long.MaxValue, full, stops).Status);
            Invalid(Evaluate(Pallets, 0, Empty, stops));
            Invalid(Evaluate(Pallets, 1, new[] { ("A", 0L) }, stops));
            Invalid(Evaluate(Pallets, 1, full, new[] { new Stop("S", None, new[] { ("B", 1L) }) }));
        }
    }
}
