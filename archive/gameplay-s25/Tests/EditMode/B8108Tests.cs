using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.OrchardWaterDrain;
using Feature = Game.Gameplay.CargoFit.Feature;
using Verdict = Game.Gameplay.CargoFit.Verdict;

namespace Game.Tests
{
    // WORKING_VALUE: synthetic contract masses in grams and continuous simulation minutes.
    public sealed class B8108Tests
    {
        const Feature Pallets = Feature.Pallets;

        [Test]
        public void KeepsFirstCrossingThroughLaterHigherPeakAndDrain()
        {
            var events = new[]
            {
                new WaterEvent("a", 1439, Flow.Add, 11),
                new WaterEvent("b", 1440, Flow.Drain, 20),
                new WaterEvent("c", 1441, Flow.Add, 30),
                new WaterEvent("d", 1442, Flow.Drain, 15)
            };
            var r = Evaluate(Pallets | Feature.Refrigeration, 1438, 100, 10, 110, events);
            Assert.AreEqual(Verdict.Compatible, r.Fit);
            Assert.AreEqual(State.Completed, r.Status);
            var s = r.Result.Value;
            Assert.AreEqual(90L, s.DryGrams);
            Assert.AreEqual(16L, s.FinalWaterGrams);
            Assert.AreEqual(106L, s.FinalGrams);
            Assert.AreEqual(121L, s.PeakGrams);
            Assert.AreEqual(1439L, s.FirstOverLimitMinute);
        }

        [Test]
        public void ExactLimitAndFullDrainAreAllowed()
        {
            var s = Evaluate(Pallets, 0, 100, 10, 110, new[]
            {
                new WaterEvent("A", 1, Flow.Add, 10),
                new WaterEvent("a", 2, Flow.Drain, 20)
            }).Result.Value;
            Assert.AreEqual(null, s.FirstOverLimitMinute);
            Assert.AreEqual(110L, s.PeakGrams);
            Assert.AreEqual(0L, s.FinalWaterGrams);
            Assert.AreEqual(90L, s.FinalGrams);
        }

        [Test]
        public void SameMinutePreservesTransientPeakInputAndRepeatability()
        {
            var events = new[]
            {
                new WaterEvent("z", 8, Flow.Add, 5),
                new WaterEvent("a", 8, Flow.Drain, 5)
            };
            var copy = (WaterEvent[])events.Clone();
            var r = Evaluate(Pallets, 7, 100, 0, 100, events);
            Assert.AreEqual(105L, r.Result.Value.PeakGrams);
            Assert.AreEqual(8L, r.Result.Value.FirstOverLimitMinute);
            Assert.AreEqual(100L, r.Result.Value.FinalGrams);
            Assert.AreEqual(r, Evaluate(Pallets, 7, 100, 0, 100, events));
            Assert.AreEqual(copy[0], events[0]);
            Assert.AreEqual(copy[1], events[1]);
        }

        [Test]
        public void CannotDrainDryMassOrBorrowFromLaterAddition()
        {
            var r = Evaluate(Pallets, 0, 100, 2, 110, new[]
            {
                new WaterEvent("z", 1, Flow.Drain, 3),
                new WaterEvent("a", 1, Flow.Add, 3)
            });
            Assert.AreEqual(State.InsufficientWater, r.Status);
            Assert.AreEqual(null, r.Result);
        }

        [Test]
        public void InitialOverloadCountsWithoutEvents()
        {
            var s = Evaluate(Pallets, 1900, 101, 0, 100, new WaterEvent[0]).Result.Value;
            Assert.AreEqual(1900L, s.FirstOverLimitMinute);
            Assert.AreEqual(101L, s.PeakGrams);
        }

        [Test]
        public void CargoFitPrecedesValidation()
        {
            void Check(Feature? declared, Verdict expected)
            {
                var r = Evaluate(declared, -1, -1, -1, -1, null);
                Assert.AreEqual(expected, r.Fit);
                Assert.AreEqual(State.NotEvaluated, r.Status);
                Assert.AreEqual(null, r.Result);
            }
            Check(null, Verdict.Unknown);
            Check((Feature)8, Verdict.Unknown);
            Check(Feature.None, Verdict.Incompatible);
            Check(Feature.LooseBulk, Verdict.Incompatible);
        }

        [Test]
        public void RejectsMalformedScheduleAndMasses()
        {
            void Invalid(long start, long gross, long water, long limit, params WaterEvent[] events)
            {
                var r = Evaluate(Pallets, start, gross, water, limit, events);
                Assert.AreEqual(State.InvalidData, r.Status);
                Assert.AreEqual(null, r.Result);
            }
            var e = new WaterEvent("x", 2, Flow.Add, 1);
            Invalid(-1, 10, 0, 10);
            Invalid(0, -1, 0, 10);
            Invalid(0, 10, -1, 10);
            Invalid(0, 10, 11, 10);
            Invalid(0, 10, 0, 0);
            Invalid(0, 10, 0, 10, null);
            Invalid(3, 10, 0, 10, e);
            Invalid(0, 10, 0, 10, e, e);
            Invalid(0, 10, 0, 10, e, new WaterEvent("y", 1, Flow.Add, 1));
            Invalid(0, 10, 0, 10, new WaterEvent(" ", 1, Flow.Add, 1));
            Invalid(0, 10, 0, 10, new WaterEvent("y", 1, (Flow)9, 1));
            Invalid(0, 10, 0, 10, new WaterEvent("y", 1, Flow.Add, 0));
            Invalid(0, 10, 0, 10, new WaterEvent("y", 1, Flow.Drain, -1));
        }

        [Test]
        public void ChecksGrossOverflowEvenWhenWaterFits()
        {
            var events = new[] { new WaterEvent("x", long.MaxValue, Flow.Add, 1) };
            var ok = Evaluate(Pallets, 0, long.MaxValue - 1, 0, long.MaxValue, events);
            Assert.AreEqual(long.MaxValue, ok.Result.Value.FinalGrams);
            Assert.AreEqual(null, ok.Result.Value.FirstOverLimitMinute);
            var bad = Evaluate(Pallets, 0, long.MaxValue, 0, long.MaxValue, events);
            Assert.AreEqual(State.InvalidData, bad.Status);
            Assert.AreEqual(null, bad.Result);
        }
    }
}
