using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.ChessTrophies;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic tournament plan and scan events.
    public class B5213Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        private static Requirement[] Plan() => new[] { new Requirement("A", 1, 1) };

        [Test]
        public void SamePlaceInTwoCategories()
        {
            var plan = new[] { new Requirement("A", 1, 1), new Requirement("a", 1, 1) };
            var scans = new[] { new Scan("x", "a", 1), new Scan("X", "A", 1) };
            var answer = Pack(Pallets | CargoFit.Feature.LooseBulk, plan, scans);
            Assert.AreEqual(CargoFit.Verdict.Compatible, answer.Status);
            Assert.IsTrue(answer.Result.Complete);
            CollectionAssert.AreEqual(scans, answer.Result.Packed);
            Assert.IsEmpty(answer.Result.Surplus);
            Assert.IsEmpty(answer.Result.WrongCategory);
        }

        [Test]
        public void ShortageAndRejectedScansKeepTheirOwnOrder()
        {
            var plan = new[] { new Requirement("B", 2, 2), new Requirement("A", 1, 1) };
            var scans = new[] {
                new Scan("z", "B", 2), new Scan("x", "A", 2), new Scan("y", "A", 1),
                new Scan("z", "B", 2), new Scan("a", "A", 1), new Scan("b", "A", 3),
                new Scan("x", "A", 2), new Scan("b", "A", 3), new Scan("c", "C", 1)
            };
            var result = Pack(Pallets, plan, scans).Result;
            Assert.IsFalse(result.Complete);
            CollectionAssert.AreEqual(new[] { new Requirement("B", 2, 1) }, result.Missing);
            CollectionAssert.AreEqual(new[] { scans[0], scans[2] }, result.Packed);
            CollectionAssert.AreEqual(new[] { scans[1], scans[8] }, result.WrongCategory);
            CollectionAssert.AreEqual(new[] { scans[4], scans[5] }, result.Surplus);
        }

        [Test]
        public void CountsNeverNeedAnIntTotal()
        {
            var plan = new[] { new Requirement("Z", int.MaxValue, int.MaxValue),
                new Requirement("A", 1, int.MaxValue) };
            CollectionAssert.AreEqual(plan, Pack(Pallets, plan, Array.Empty<Scan>()).Result.Missing);
            var result = Pack(Pallets, plan, new[] { new Scan("s", "Z", int.MaxValue) }).Result;
            Assert.AreEqual(int.MaxValue - 1, result.Missing[0].Quantity);
            Assert.AreEqual(int.MaxValue, result.Missing[1].Quantity);
        }

        [Test]
        public void CargoGatePrecedesInputValidation()
        {
            var unknown = Pack(null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Status);
            Assert.IsNull(unknown.Result);
            var incompatible = Pack(CargoFit.Feature.None, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatible.Status);
            Assert.IsNull(incompatible.Result);
            Assert.AreEqual(CargoFit.Verdict.Unknown, Pack((CargoFit.Feature)int.MaxValue, null, null).Status);
        }

        [Test]
        public void InvalidPlan()
        {
            var empty = Array.Empty<Scan>();
            Assert.Throws<ArgumentNullException>(() => Pack(Pallets, null, empty));
            Assert.Throws<ArgumentException>(() => Pack(Pallets, Array.Empty<Requirement>(), empty));
            Assert.Throws<ArgumentException>(() => Pack(Pallets, new[] { Plan()[0], Plan()[0] }, empty));
            Assert.Throws<ArgumentException>(() => Pack(Pallets, new[] { new Requirement(" ", 1, 1) }, empty));
            Assert.Throws<ArgumentException>(() => Pack(Pallets, new[] { new Requirement("A", 0, 1) }, empty));
            Assert.Throws<ArgumentException>(() => Pack(Pallets, new[] { new Requirement("A", 1, -1) }, empty));
        }

        [Test]
        public void InvalidScans()
        {
            Assert.Throws<ArgumentNullException>(() => Pack(Pallets, Plan(), null));
            Assert.Throws<ArgumentException>(() => Pack(Pallets, Plan(), new[] { new Scan(null, "A", 1) }));
            Assert.Throws<ArgumentException>(() => Pack(Pallets, Plan(), new[] { new Scan("s", "", 1) }));
            Assert.Throws<ArgumentException>(() => Pack(Pallets, Plan(), new[] { new Scan("s", "A", -1) }));
            Assert.Throws<ArgumentException>(() => Pack(Pallets, Plan(),
                new[] { new Scan("s", "A", 1), new Scan("s", "B", 1) }));
        }

        [Test]
        public void ReplayPreservesInputs()
        {
            var plan = new[] { new Requirement("B", 1, 2), new Requirement("A", 1, 1) };
            var scans = new[] { new Scan("z", "B", 1), new Scan("a", "B", 1) };
            var originalPlan = (Requirement[])plan.Clone();
            var originalScans = (Scan[])scans.Clone();
            var first = Pack(Pallets, plan, scans).Result;
            var second = Pack(Pallets, plan, scans).Result;
            CollectionAssert.AreEqual(originalPlan, plan);
            CollectionAssert.AreEqual(originalScans, scans);
            CollectionAssert.AreEqual(originalScans, first.Packed);
            CollectionAssert.AreEqual(first.Packed, second.Packed);
            CollectionAssert.AreEqual(first.Missing, second.Missing);
        }
    }
}
