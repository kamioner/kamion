using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.PuppetStageRelease;

namespace Game.Tests.EditMode
{
    // Fictional scenario, WORKING_VALUE.
    public class B11010Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        private static readonly Stage[] Plan =
        {
            new Stage("a", new Line("z", 4), new Line("A", 3)),
            new Stage("Z", new Line("lampy", 3), new Line("lalki", 2))
        };

        [Test]
        public void PartialReceiptsLeaveExactShortagesAndFirstMinute()
        {
            var result = Evaluate(Pallets, Plan, new[]
            {
                new Receipt("3", "Z", 1439, new Line("lampy", 2)),
                new Receipt("2", "a", 1440, new Line("z", 1)),
                new Receipt("1", "Z", 1440, new Line("lalki", 2)),
                new Receipt("4", "Z", 1445, new Line("lampy", 1)),
                new Receipt("5", "Z", 1450, new Line("lampy", 1))
            });
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Status);
            Assert.AreEqual(2, result.Stages.Count);
            var ready = result.Stages[0];
            Assert.AreEqual("Z", ready.StageId);
            Assert.AreEqual(1445L, ready.ReadyMinute);
            Assert.AreEqual(0, ready.Missing.Count);
            var pending = result.Stages[1];
            Assert.AreEqual("a", pending.StageId);
            Assert.IsNull(pending.ReadyMinute);
            Assert.AreEqual(2, pending.Missing.Count);
            Assert.AreEqual(new Line("A", 3), pending.Missing[0]);
            Assert.AreEqual(new Line("z", 3), pending.Missing[1]);
        }

        [Test]
        public void LastReceiptCompletesBothCategories()
        {
            var first = new Receipt("b", "Z", 7, new Line("lampy", 2), new Line("lalki", 1));
            var before = Evaluate(Pallets, Plan, new[] { first }).Stages[0];
            Assert.IsNull(before.ReadyMinute);
            Assert.AreEqual(new Line("lalki", 1), before.Missing[0]);
            Assert.AreEqual(new Line("lampy", 1), before.Missing[1]);
            var last = new Receipt("a", "Z", 8, new Line("lampy", 1), new Line("lalki", 1));
            var after = Evaluate(Pallets, Plan, new[] { first, last }).Stages[0];
            Assert.AreEqual(8L, after.ReadyMinute);
            Assert.AreEqual(0, after.Missing.Count);
        }

        [Test]
        public void CargoFitGatesBeforeValidation()
        {
            var unknown = Evaluate(null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Status);
            Assert.IsNull(unknown.Stages);
            var rejected = Evaluate(CargoFit.Feature.None, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, rejected.Status);
            Assert.IsNull(rejected.Stages);
        }

        [Test]
        public void InvalidPlan()
        {
            var empty = Array.Empty<Receipt>();
            var line = new Line("x", 1);
            Assert.Throws<ArgumentException>(() => Evaluate(Pallets, new[] { Plan[0], Plan[0] }, empty));
            Assert.Throws<ArgumentException>(() => Evaluate(Pallets, new[] { new Stage(" ", line) }, empty));
            Assert.Throws<ArgumentException>(() => Evaluate(Pallets, new[] { new Stage("s", line, line) }, empty));
            Assert.Throws<ArgumentException>(() => Evaluate(Pallets, new[] { new Stage("s") }, empty));
            Assert.Throws<ArgumentException>(() => Evaluate(Pallets, new[] { new Stage("s", new Line("x", 0)) }, empty));
        }

        [Test]
        public void InvalidReceipts()
        {
            var item = new Line("z", 1);
            var first = new Receipt("r", "a", 2, item);
            void Reject(params Receipt[] events) =>
                Assert.Throws<ArgumentException>(() => Evaluate(Pallets, Plan, events));
            Reject(first, first);
            Reject(first, new Receipt("s", "a", 1, item));
            Reject(new Receipt("s", "a", -1, item));
            Reject(new Receipt("s", "A", 1, item));
            Reject(new Receipt("s", "Z", 1, item));
            Reject(new Receipt("s", "a", 1, item, item));
            Reject(new Receipt("s", "a", 1, new Line("z", -1)));
            Reject(new Receipt("", "a", 1, item));
        }

        [Test]
        public void RepeatableWithoutMutationOrOverflow()
        {
            var maximum = new Line("x", long.MaxValue);
            var plan = new[] { new Stage("s", maximum) };
            var events = new[]
            {
                new Receipt("z", "s", 0, new Line("x", 1)),
                new Receipt("a", "s", long.MaxValue, maximum),
                new Receipt("b", "s", long.MaxValue, maximum)
            };
            for (int i = 0; i < 2; i++)
            {
                var stage = Evaluate(Pallets, plan, events).Stages[0];
                Assert.AreEqual(long.MaxValue, stage.ReadyMinute);
                Assert.AreEqual(0, stage.Missing.Count);
                Assert.AreEqual(maximum, plan[0].Required[0]);
                Assert.AreEqual("z", events[0].Id);
                Assert.AreEqual(new Line("x", 1), events[0].Items[0]);
            }
        }
    }
}
