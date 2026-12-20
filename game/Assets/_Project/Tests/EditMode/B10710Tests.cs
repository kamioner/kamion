using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.BirdingTowerRelease;

namespace Game.Tests.EditMode
{
    // Fictional scenario, WORKING_VALUE.
    public class B10710Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        private static Tower North() => new Tower("N", new[] { new Item("scope", 3), new Item("Stand", 2) });

        private static Receipt Drop(string id, long minute, params Item[] items) =>
            new Receipt(id, "N", minute, items);

        [Test]
        public void PartialReceiptsKeepFirstMinuteAndSeparateShortages()
        {
            var towers = new[] { new Tower("a", North().Required), North() };
            var receipts = new[]
            {
                Drop("z", 1439, new Item("scope", 1), new Item("Stand", 2)),
                new Receipt("b", "a", 1439, new[] { new Item("scope", 2) }),
                Drop("a", 1443, new Item("scope", 2)),
                Drop("c", 1500, new Item("scope", 1))
            };
            var result = Evaluate(Pallets, towers, receipts);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Status);
            Assert.AreEqual(2, result.Towers.Count);
            var first = result.Towers[0];
            Assert.AreEqual("N", first.TowerId);
            Assert.AreEqual(1443L, first.ReadyMinute);
            Assert.AreEqual(0, first.Missing.Count);
            var second = result.Towers[1];
            Assert.AreEqual("a", second.TowerId);
            Assert.IsNull(second.ReadyMinute);
            Assert.AreEqual(2, second.Missing.Count);
            Assert.AreEqual(new Item("Stand", 2), second.Missing[0]);
            Assert.AreEqual(new Item("scope", 1), second.Missing[1]);
        }

        [Test]
        public void FinalReceiptCompletesTwoCategories()
        {
            var receipts = new[]
            {
                Drop("z", 4, new Item("scope", 2), new Item("Stand", 1)),
                Drop("a", 7, new Item("Stand", 1), new Item("scope", 1))
            };
            var tower = Evaluate(Pallets, new[] { North() }, receipts).Towers[0];
            Assert.AreEqual(7L, tower.ReadyMinute);
            Assert.AreEqual(0, tower.Missing.Count);
        }

        [Test]
        public void CargoGatePrecedesInputValidation()
        {
            var unknown = Evaluate(null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Status);
            Assert.IsNull(unknown.Towers);
            var blocked = Evaluate(CargoFit.Feature.None, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, blocked.Status);
            Assert.IsNull(blocked.Towers);
        }

        [Test]
        public void InvalidDataIsRejected()
        {
            var towers = new[] { North() };
            var empty = Array.Empty<Receipt>();
            var one = new Item("scope", 1);
            var valid = Drop("r", 1, one);
            Assert.Throws<ArgumentException>(() => Evaluate(Pallets, null, empty));
            Assert.Throws<ArgumentException>(() => Evaluate(Pallets, towers, null));
            Assert.Throws<ArgumentException>(() => Evaluate(Pallets, new[] { North(), North() }, empty));
            Assert.Throws<ArgumentException>(() => Evaluate(Pallets, new[] { new Tower(" ", new[] { one }) }, empty));
            Assert.Throws<ArgumentException>(() => Evaluate(Pallets, new[] { new Tower("N", new[] { one, one }) }, empty));
            Assert.Throws<ArgumentException>(() => Evaluate(Pallets, towers, new[] { valid, valid }));
            Assert.Throws<ArgumentException>(() => Evaluate(Pallets, towers, new[] { valid, Drop("x", 0, one) }));
            Assert.Throws<ArgumentException>(() => Evaluate(Pallets, towers, new[] { Drop("x", -1, one) }));
            Assert.Throws<ArgumentException>(() => Evaluate(Pallets, towers, new[] { Drop("", 0, one) }));
            Assert.Throws<ArgumentException>(() => Evaluate(Pallets, towers, new[] { Drop("x", 0) }));
            Assert.Throws<ArgumentException>(() => Evaluate(Pallets, towers, new[] { Drop("x", 0, one, one) }));
            Assert.Throws<ArgumentException>(() => Evaluate(Pallets, towers, new[] { Drop("x", 0, new Item("scope", 0)) }));
            Assert.Throws<ArgumentException>(() => Evaluate(Pallets, towers, new[] { Drop("x", 0, new Item("Scope", 1)) }));
            Assert.Throws<ArgumentException>(() => Evaluate(Pallets, towers, new[] { new Receipt("x", "n", 0, new[] { one }) }));
        }

        [Test]
        public void EqualMinutesAndSurplusAreRepeatableWithoutMutation()
        {
            var max = new Item("scope", long.MaxValue);
            var towers = new[] { new Tower("N", new[] { max }) };
            var receipts = new[] { Drop("z", 0, new Item("scope", 1)), Drop("a", 0, max) };
            var before = Evaluate(Pallets, towers, Array.Empty<Receipt>()).Towers[0];
            Assert.IsNull(before.ReadyMinute);
            Assert.AreEqual(max, before.Missing[0]);
            var first = Evaluate(Pallets, towers, receipts).Towers[0];
            var repeated = Evaluate(Pallets, towers, receipts).Towers[0];
            Assert.AreEqual(0L, first.ReadyMinute);
            Assert.AreEqual(first.ReadyMinute, repeated.ReadyMinute);
            Assert.AreEqual(0, repeated.Missing.Count);
            Assert.AreEqual("z", receipts[0].Id);
            Assert.AreEqual(max, receipts[1].Items[0]);
            Assert.AreEqual(max, towers[0].Required[0]);
        }
    }
}
