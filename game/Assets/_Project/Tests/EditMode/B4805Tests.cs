using System;
using System.Linq;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.CandleMix;

namespace Game.Tests.EditMode
{
    // Dane przykładów WORKING_VALUE.
    public class B4805Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        static Quantity R(int n) => new Quantity("red", n);
        static Quantity W(int n) => new Quantity("white", n);

        [Test]
        public void GatePrecedesCalculation()
        {
            var unknown = Solve(null, -1, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Status);
            Assert.IsNull(unknown.Result);
            var rejected = Solve(CargoFit.Feature.None, -1, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, rejected.Status);
            Assert.IsNull(rejected.Result);
            Assert.AreEqual(CargoFit.Verdict.Compatible,
                Solve(Pallets, 0, new Quantity[0], new Carton[0]).Status);
        }

        [Test]
        public void LargestCartonLoses()
        {
            var demand = new[] { W(6), R(6) };
            var boxes = new[] { new Carton("C", R(2), W(4)), new Carton("A", R(9), W(1)),
                new Carton("B", R(4), W(2)) };
            var plan = Solve(Pallets, 2, demand, boxes).Result;
            CollectionAssert.AreEqual(new[] { "B", "C" }, plan.CartonIds);
            Assert.IsTrue(plan.Complete);
            Assert.AreEqual(0, plan.Surplus);
            Assert.AreEqual("C", boxes[0].Id);
            Assert.AreEqual("white", demand[0].Color);
            Assert.AreEqual(2, boxes[0].Contents[0].Units);
            var greedy = Solve(Pallets, 2, demand, boxes.Take(2).ToArray()).Result;
            Assert.AreEqual(1, greedy.Missing);
            Assert.AreEqual(5, greedy.Surplus);
            Assert.AreEqual("white", greedy.Colors[0].Color);
            Assert.AreEqual(1, greedy.Colors[0].Missing);
            Assert.AreEqual(5, greedy.Colors[1].Surplus);
        }

        [Test]
        public void SurplusThenCountThenOrdinal()
        {
            var demand = new[] { R(2) };
            var boxes = new[] { new Carton("a", R(2)), new Carton("Z", R(2)),
                new Carton("A", R(1)), new Carton("B", R(1)), new Carton("0", R(3)) };
            CollectionAssert.AreEqual(new[] { "Z" }, Solve(Pallets, 2, demand, boxes).Result.CartonIds);
            CollectionAssert.AreEqual(new[] { "A", "B" },
                Solve(Pallets, 2, demand, boxes.Skip(2).ToArray()).Result.CartonIds);
        }

        [Test]
        public void PartialEmptyAndWideTotals()
        {
            const int max = int.MaxValue;
            var demand = new[] { R(max), W(max), new Quantity("extra", 0) };
            var boxes = new[] { new Carton("A", R(max), new Quantity("extra", max)),
                new Carton("B", W(max), new Quantity("extra", max)) };
            var empty = Solve(Pallets, 0, demand, boxes).Result;
            Assert.IsEmpty(empty.CartonIds);
            Assert.AreEqual(2L * max, empty.Missing);
            Assert.IsFalse(Solve(Pallets, 1, demand, new Carton[0]).Result.Complete);
            var plan = Solve(Pallets, max, demand, boxes).Result;
            Assert.AreEqual(2L * max, plan.Surplus);
            Assert.AreEqual(2L * max, plan.Colors[2].Delivered);
            Assert.IsTrue(plan.Complete);
        }

        [Test]
        public void InvalidDataEvenWithNoSlots()
        {
            var demand = new[] { R(1) };
            var box = new Carton("A", R(1));
            void Invalid(params Carton[] boxes) =>
                Assert.Throws<ArgumentException>(() => Solve(Pallets, 0, demand, boxes));
            Invalid(box, box);
            Invalid(new Carton(" ", R(1)));
            Invalid(new Carton("A"));
            Invalid(new Carton("A", W(1)));
            Invalid(new Carton("A", R(0)));
            Invalid(new Carton("A", R(1), R(2)));
            Assert.Throws<ArgumentException>(() => Solve(Pallets, 0, new[] { R(-1) }, new Carton[0]));
            Assert.Throws<ArgumentException>(() => Solve(Pallets, 0, new[] { R(1), R(2) }, new Carton[0]));
            Assert.Throws<ArgumentException>(() => Solve(Pallets, 0, new[] { default(Quantity) }, new Carton[0]));
            Assert.Throws<ArgumentOutOfRangeException>(() => Solve(Pallets, -1, demand, new Carton[0]));
            Assert.Throws<ArgumentNullException>(() => Solve(Pallets, 0, null, new Carton[0]));
            Assert.Throws<ArgumentNullException>(() => Solve(Pallets, 0, demand, null));
        }

        [Test]
        public void MatchesIndependentBitMasks()
        {
            var boxes = new[] { new Carton("d", R(2), W(3)), new Carton("a", R(4)),
                new Carton("c", W(5)), new Carton("b", R(3), W(1)), new Carton("e", R(1), W(2)) };
            for (int r = 0; r <= 8; r++)
            for (int w = 0; w <= 8; w++)
            for (int slots = 0; slots <= boxes.Length; slots++)
            {
                var expected = (from mask in Enumerable.Range(0, 1 << boxes.Length)
                                let set = boxes.Where((_, i) => (mask & (1 << i)) != 0).ToArray()
                                where set.Length <= slots
                                let items = set.SelectMany(b => b.Contents)
                                let dr = items.Where(q => q.Color == "red").Sum(q => q.Units) - r
                                let dw = items.Where(q => q.Color == "white").Sum(q => q.Units) - w
                                select new {
                                    Missing = Math.Max(0, -dr) + Math.Max(0, -dw),
                                    Surplus = Math.Max(0, dr) + Math.Max(0, dw),
                                    Ids = string.Concat(set.Select(b => b.Id).OrderBy(id => id, StringComparer.Ordinal))
                                }).OrderBy(x => x.Missing).ThenBy(x => x.Surplus)
                                  .ThenBy(x => x.Ids.Length).ThenBy(x => x.Ids, StringComparer.Ordinal).First();
                var actual = Solve(Pallets, slots, new[] { R(r), W(w) }, boxes).Result;
                Assert.AreEqual(expected.Ids, string.Concat(actual.CartonIds));
                Assert.AreEqual(expected.Missing, actual.Missing);
                Assert.AreEqual(expected.Surplus, actual.Surplus);
            }
        }
    }
}
