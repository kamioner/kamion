using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.JudoMatAreaRelease;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: fictional tournament quantities and simulation minutes.
    public class B10510Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        static Area Field(string id) => new Area
        {
            Id = id, Required = new[] { new Item("tatami", 4), new Item("Zegar", 2) }
        };

        static Receipt Delivery(string id, long minute, params Item[] items) =>
            new Receipt { Id = id, Minute = minute, AreaId = "A", Items = items };

        [Test]
        public void PartialReceiptsKeepFirstOpeningAndExactShortages()
        {
            var other = Delivery("r0", 0, new Item("tatami", 1));
            other.AreaId = "a";
            var result = Evaluate(Pallets, new[] { Field("a"), Field("A") }, new[]
            {
                other,
                Delivery("r1", 1, new Item("tatami", 4)),
                Delivery("r2", 2, new Item("tatami", 1)),
                Delivery("r3", 5, new Item("Zegar", 3)),
                Delivery("r4", 9, new Item("Zegar", 1))
            });
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Status);
            Assert.AreEqual(2, result.Areas.Length);
            var first = result.Areas[0];
            Assert.AreEqual("A", first.AreaId);
            Assert.AreEqual(5L, first.ReadyMinute);
            Assert.AreEqual(0, first.Missing.Length);
            var second = result.Areas[1];
            Assert.AreEqual("a", second.AreaId);
            Assert.IsNull(second.ReadyMinute);
            Assert.AreEqual(2, second.Missing.Length);
            Assert.AreEqual(new Item("Zegar", 2), second.Missing[0]);
            Assert.AreEqual(new Item("tatami", 3), second.Missing[1]);
        }

        [Test]
        public void LastReceiptCompletesBothCategories()
        {
            var areas = new[] { Field("A") };
            var first = Delivery("z", 1439, new Item("tatami", 3), new Item("Zegar", 1));
            var last = Delivery("a", 1440, new Item("Zegar", 1), new Item("tatami", 1));
            var before = Evaluate(Pallets, areas, new[] { first }).Areas[0];
            Assert.IsNull(before.ReadyMinute);
            Assert.AreEqual(2, before.Missing.Length);
            Assert.AreEqual(new Item("Zegar", 1), before.Missing[0]);
            Assert.AreEqual(new Item("tatami", 1), before.Missing[1]);
            var after = Evaluate(Pallets, areas, new[] { first, last }).Areas[0];
            Assert.AreEqual(1440L, after.ReadyMinute);
            Assert.AreEqual(0, after.Missing.Length);
        }

        [Test]
        public void FitPrecedesValidation()
        {
            var unknown = Evaluate(null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Status);
            Assert.IsNull(unknown.Areas);
            var rejected = Evaluate(CargoFit.Feature.None, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, rejected.Status);
            Assert.IsNull(rejected.Areas);
        }

        [Test]
        public void InvalidDataAndOverflowAreRejected()
        {
            var areas = new[] { Field("A") };
            var unit = new Item("tatami", 1);
            var one = Delivery("one", 1, unit);
            Assert.Throws<ArgumentException>(() => Evaluate(Pallets, null, null));
            Assert.Throws<ArgumentException>(() => Evaluate(Pallets, new[] { Field(" ") }, new[] { one }));
            Assert.Throws<ArgumentException>(() => Evaluate(Pallets, new[] { Field("A"), Field("A") }, new[] { one }));
            Assert.Throws<ArgumentException>(() => Evaluate(Pallets, new[] { Field("B") }, new[] { one }));
            void Invalid(params Receipt[] log) => Assert.Throws<ArgumentException>(() => Evaluate(Pallets, areas, log));
            Invalid(one, one);
            Invalid(Delivery("", 0, unit));
            Invalid(Delivery("r", -1, unit));
            Invalid(one, Delivery("r", 0, unit));
            Invalid(Delivery("r", 0, unit, unit));
            Invalid(Delivery("r", 0, new Item("pas", 1)));
            Invalid(Delivery("r", 0, new Item("tatami", 0)));
            Invalid(one, Delivery("r", 2, new Item("tatami", long.MaxValue)));
            areas[0].Required = new[] { unit, unit };
            Invalid();
            areas[0].Required = new[] { new Item("tatami", -1) };
            Invalid();
        }

        [Test]
        public void RepeatedEvaluationPreservesInputsAndZeroMinute()
        {
            var areas = new[] { Field("a"), Field("A") };
            var log = new[] { Delivery("z", 0, new Item("tatami", 4)), Delivery("a", 0, new Item("Zegar", 2)) };
            for (int i = 0; i < 2; i++)
            {
                var rows = Evaluate(Pallets, areas, log).Areas;
                Assert.AreEqual(0L, rows[0].ReadyMinute);
                Assert.IsNull(rows[1].ReadyMinute);
                Assert.AreEqual(new Item("tatami", 4), rows[1].Missing[1]);
                Assert.AreEqual("a", areas[0].Id);
                Assert.AreEqual(new Item("tatami", 4), areas[1].Required[0]);
                Assert.AreEqual("z", log[0].Id);
                Assert.AreEqual(new Item("Zegar", 2), log[1].Items[0]);
            }
        }
    }
}
