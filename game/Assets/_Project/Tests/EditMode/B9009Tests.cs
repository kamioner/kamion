using System;
using Game.Gameplay;
using NUnit.Framework;
using Span = Game.Gameplay.GlazingRackExposure.Span;
using Feature = Game.Gameplay.CargoFit.Feature;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: fictional rain, cover gaps and exposure limits in simulation minutes.
    public sealed class B9009Tests
    {
        private const Feature Pallets = Feature.Pallets;

        private static Span[] RainTypical() => new[]
        {
            new Span("r2", 50, 70),
            new Span("r1", 10, 40)
        };

        private static Span[] GapsTypical() => new[]
        {
            new Span("u2", 35, 60),
            new Span("u1", 0, 30)
        };

        [Test]
        public void TypicalIntersectionExhaustsPositiveLimit()
        {
            var result = GlazingRackExposure.Evaluate(Pallets, 25, RainTypical(), GapsTypical());
            Assert.AreEqual(GlazingRackExposure.Status.Exhausted, result.State);
            Assert.AreEqual(35L, result.TotalMinutes);
            Assert.AreEqual(40L, result.ExhaustedAtMinute);
        }

        [Test]
        public void OverlappingRainDoesNotDoubleCountTime()
        {
            var rain = new[] { new Span("b", 10, 30), new Span("a", 0, 20) };
            var gaps = new[] { new Span("u", 0, 40) };
            var result = GlazingRackExposure.Evaluate(Pallets, 30, rain, gaps);
            Assert.AreEqual(GlazingRackExposure.Status.Exhausted, result.State);
            Assert.AreEqual(30L, result.TotalMinutes);
            Assert.AreEqual(30L, result.ExhaustedAtMinute);

            var shortLimit = GlazingRackExposure.Evaluate(Pallets, 31, rain, gaps);
            Assert.AreEqual(GlazingRackExposure.Status.NoSolution, shortLimit.State);
            Assert.AreEqual(30L, shortLimit.TotalMinutes);
            Assert.IsNull(shortLimit.ExhaustedAtMinute);
        }

        [Test]
        public void NestedAndTouchingGapsCountOnceAndKeepHalfOpenEnd()
        {
            var rain = new[] { new Span("r", 0, 20) };
            var gaps = new[]
            {
                new Span("g2", 10, 20),
                new Span("g1", 0, 10),
                new Span("g3", 5, 12)
            };
            var result = GlazingRackExposure.Evaluate(Pallets, 20, rain, gaps);
            Assert.AreEqual(GlazingRackExposure.Status.Exhausted, result.State);
            Assert.AreEqual(20L, result.TotalMinutes);
            Assert.AreEqual(20L, result.ExhaustedAtMinute);
        }

        [Test]
        public void SameStartUsesOrdinalIdWithoutChangingUnion()
        {
            var rain = new[] { new Span("a", 0, 8), new Span("Z", 0, 12) };
            var gaps = new[] { new Span("u", 4, 20) };
            var result = GlazingRackExposure.Evaluate(Pallets, 8, rain, gaps);
            Assert.AreEqual(GlazingRackExposure.Status.Exhausted, result.State);
            Assert.AreEqual(8L, result.TotalMinutes);
            Assert.AreEqual(12L, result.ExhaustedAtMinute);
        }

        [Test]
        public void RejectsInvalidSpansLimitAndDeclarations()
        {
            var rain = RainTypical();
            var gaps = GapsTypical();
            Assert.AreEqual(GlazingRackExposure.Status.InvalidInput,
                GlazingRackExposure.Evaluate(Pallets, 0, rain, gaps).State);
            Assert.AreEqual(GlazingRackExposure.Status.InvalidInput,
                GlazingRackExposure.Evaluate(Pallets, 5, null, gaps).State);
            Assert.AreEqual(GlazingRackExposure.Status.InvalidInput,
                GlazingRackExposure.Evaluate(Pallets, 5, rain, null).State);
            Assert.AreEqual(GlazingRackExposure.Status.InvalidInput,
                GlazingRackExposure.Evaluate(Pallets, 5, new[] { new Span("r1", 10, 40), new Span("r1", 50, 60) }, gaps).State);
            Assert.AreEqual(GlazingRackExposure.Status.InvalidInput,
                GlazingRackExposure.Evaluate(Pallets, 5, new[] { new Span(" ", 0, 1) }, gaps).State);
            Assert.AreEqual(GlazingRackExposure.Status.InvalidInput,
                GlazingRackExposure.Evaluate(Pallets, 5, new[] { new Span("r", -1, 2) }, gaps).State);
            Assert.AreEqual(GlazingRackExposure.Status.InvalidInput,
                GlazingRackExposure.Evaluate(Pallets, 5, new[] { new Span("r", 4, 4) }, gaps).State);
            Assert.AreEqual(GlazingRackExposure.Status.InvalidInput,
                GlazingRackExposure.Evaluate(Pallets, 5, rain, new[] { new Span("u", 8, 3) }).State);

            var unknown = GlazingRackExposure.Evaluate(null, 25, rain, gaps);
            Assert.AreEqual(GlazingRackExposure.Status.Unknown, unknown.State);
            Assert.IsNull(unknown.TotalMinutes);
            Assert.AreEqual(GlazingRackExposure.Status.Incompatible,
                GlazingRackExposure.Evaluate(Feature.None, 25, rain, gaps).State);
            Assert.AreEqual(GlazingRackExposure.Status.Unknown,
                GlazingRackExposure.Evaluate((Feature)8, 25, rain, gaps).State);
        }

        [Test]
        public void EmptyExposureIsNoSolutionAndLargeMinutesDoNotWrap()
        {
            var empty = GlazingRackExposure.Evaluate(Pallets, 1, Array.Empty<Span>(), Array.Empty<Span>());
            Assert.AreEqual(GlazingRackExposure.Status.NoSolution, empty.State);
            Assert.AreEqual(0L, empty.TotalMinutes);
            Assert.IsNull(empty.ExhaustedAtMinute);

            var wide = GlazingRackExposure.Evaluate(Pallets, long.MaxValue,
                new[] { new Span("r", 0, long.MaxValue) },
                new[] { new Span("u", 0, long.MaxValue) });
            Assert.AreEqual(GlazingRackExposure.Status.Exhausted, wide.State);
            Assert.AreEqual(long.MaxValue, wide.TotalMinutes);
            Assert.AreEqual(long.MaxValue, wide.ExhaustedAtMinute);
        }

        [Test]
        public void RepeatDoesNotMutateInputs()
        {
            var rain = RainTypical();
            var gaps = GapsTypical();
            var rainCopy = (Span[])rain.Clone();
            var gapsCopy = (Span[])gaps.Clone();
            var first = GlazingRackExposure.Evaluate(Pallets | Feature.Refrigeration, 25, rain, gaps);
            var second = GlazingRackExposure.Evaluate(Pallets | Feature.Refrigeration, 25, rain, gaps);
            Assert.AreEqual(first.State, second.State);
            Assert.AreEqual(first.TotalMinutes, second.TotalMinutes);
            Assert.AreEqual(first.ExhaustedAtMinute, second.ExhaustedAtMinute);
            Assert.AreEqual(rainCopy, rain);
            Assert.AreEqual(gapsCopy, gaps);
            Assert.AreEqual("r2", rain[0].Id);
            Assert.AreEqual("u2", gaps[0].Id);
        }
    }
}
