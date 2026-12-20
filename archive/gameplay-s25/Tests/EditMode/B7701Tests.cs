using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.CulletColor;
using Feature = Game.Gameplay.CargoFit.Feature;
using Verdict = Game.Gameplay.CargoFit.Verdict;

namespace Game.Tests
{
    // WORKING_VALUE: synthetic route, colors and masses in grams.
    public sealed class B7701Tests
    {
        private const Feature Bulk = Feature.LooseBulk;
        private static readonly (string, string)[] Matrix = { ("green", "clear") };

        private static void Check(Container[] route, long limit, int count, long grams, StopReason reason)
        {
            var plan = Plan(Bulk, "green", limit, Matrix, route);
            Assert.AreEqual(Verdict.Compatible, plan.Status);
            Assert.AreEqual(count, plan.Load.Value.Count);
            Assert.AreEqual(grams, plan.Load.Value.MassG);
            Assert.AreEqual(reason, plan.Load.Value.Reason);
        }

        [Test]
        public void ExactLimitAndRepeatPreserveInputs()
        {
            var route = new[] { new Container("z", "green", 6), new Container("Z", "clear", 4) };
            var original = (Container[])route.Clone();
            Check(route, 10, 2, 10, StopReason.EndOfRoute);
            Check(route, 10, 2, 10, StopReason.EndOfRoute);
            Assert.AreEqual(original, route);
            Assert.AreEqual(("green", "clear"), Matrix[0]);
        }

        [Test]
        public void NeverSkipForeignColorOrSortById()
        {
            Check(new[] { new Container("z", "green", 2), new Container("b", "amber", 1),
                new Container("a", "clear", 3) }, 10, 1, 2, StopReason.ForbiddenColor);
        }

        [Test]
        public void DirectionMatters()
        {
            var plan = Plan(Bulk | Feature.Pallets, "clear", 10, Matrix,
                new[] { new Container("a", "green", 1) });
            Assert.AreEqual(Verdict.Compatible, plan.Status);
            Assert.AreEqual(0, plan.Load.Value.Count);
            Assert.AreEqual(StopReason.ForbiddenColor, plan.Load.Value.Reason);
        }

        [Test]
        public void ColorWinsSimultaneousFailure()
        {
            Check(new[] { new Container("a", "Green", 2) }, 1, 0, 0, StopReason.ForbiddenColor);
        }

        [Test]
        public void NoPartialLoadOrLaterReplacement()
        {
            Check(new[] { new Container("a", "clear", 7), new Container("b", "green", 4),
                new Container("c", "green", 3) }, 10, 1, 7, StopReason.MassLimit);
        }

        [Test]
        public void OverflowIsCapacityStop()
        {
            Check(new[] { new Container("a", "green", long.MaxValue), new Container("b", "clear", 1) },
                long.MaxValue, 1, long.MaxValue, StopReason.MassLimit);
        }

        [Test]
        public void EmptyRouteAndZeroCapacity()
        {
            Check(Array.Empty<Container>(), 0, 0, 0, StopReason.EndOfRoute);
            Check(new[] { new Container("a", "green", 1) }, 0, 0, 0, StopReason.MassLimit);
        }

        [Test]
        public void FitBeforeValidation()
        {
            var unknown = Plan(null, null, -1, null, null);
            Assert.AreEqual(Verdict.Unknown, unknown.Status);
            Assert.IsFalse(unknown.Load.HasValue);
            var unsupported = Plan((Feature)128, null, -1, null, null);
            Assert.AreEqual(Verdict.Unknown, unsupported.Status);
            Assert.IsFalse(unsupported.Load.HasValue);
            var incompatible = Plan(Feature.Pallets, null, -1, null, null);
            Assert.AreEqual(Verdict.Incompatible, incompatible.Status);
            Assert.IsFalse(incompatible.Load.HasValue);
        }

        [Test]
        public void InvalidDefinitions()
        {
            var empty = Array.Empty<Container>();
            Assert.Throws<ArgumentNullException>(() => Plan(Bulk, "g", 1, null, empty));
            Assert.Throws<ArgumentNullException>(() => Plan(Bulk, "g", 1, Matrix, null));
            Assert.Throws<ArgumentException>(() => Plan(Bulk, " ", 1, Matrix, empty));
            Assert.Throws<ArgumentOutOfRangeException>(() => Plan(Bulk, "g", -1, Matrix, empty));
            Assert.Throws<ArgumentException>(() => Plan(Bulk, "g", 1, new[] { ("g", "") }, empty));
            Assert.Throws<ArgumentException>(() => Plan(Bulk, "g", 1, new[] { (" g", "x") }, empty));
            Assert.Throws<ArgumentException>(() => Plan(Bulk, "g", 1, new[] { Matrix[0], Matrix[0] }, empty));
        }

        [Test]
        public void InvalidContainersEvenAfterStop()
        {
            var first = new Container("a", "amber", 1);
            void Reject(Container next) => Plan(Bulk, "green", 1, Matrix, new[] { first, next });
            Assert.Throws<ArgumentException>(() => Reject(new Container("a", "green", 2)));
            Assert.Throws<ArgumentException>(() => Reject(new Container(null, "green", 2)));
            Assert.Throws<ArgumentException>(() => Reject(new Container("b", " ", 2)));
            Assert.Throws<ArgumentOutOfRangeException>(() => Reject(new Container("b", "green", 0)));
            Assert.Throws<ArgumentOutOfRangeException>(() => Reject(new Container("b", "green", -1)));
        }
    }
}
