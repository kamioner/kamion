using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.OrchestraWorkshop;

namespace Game.Tests.EditMode
{
    public class B4514Tests
    {
        // WORKING_VALUE: synthetic manifest, codes and priorities.
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void GroupsByCaseAndCodeInEitherOrder()
        {
            var ids = new[] { "z", "a", "Z", "b", "A", "B", "c" };
            var rules = new[] { ("low", 0), ("x", int.MaxValue), ("X", int.MaxValue) };
            var reports = new[] {
                ("a", "low"), ("A", "x"), ("a", "x"), ("b", "?"),
                ("a", "X"), ("a", "X"), ("b", "X"), ("B", "?"), ("c", "low")
            };
            for (int pass = 0; pass < 2; pass++)
            {
                var snapshot = reports.Clone();
                var result = Evaluate(Pallets | CargoFit.Feature.LooseBulk, ids, rules, reports);
                Assert.AreEqual(CargoFit.Verdict.Compatible, result.Status);
                CollectionAssert.AreEqual(new[] {
                    new Repair("A", "x", int.MaxValue), new Repair("a", "X", int.MaxValue),
                    new Repair("c", "low", 0)
                }, result.Plan.Workshop);
                CollectionAssert.AreEqual(new[] { "Z", "z" }, result.Plan.Warehouse);
                CollectionAssert.AreEqual(new[] { "B", "b" }, result.Plan.Review);
                CollectionAssert.AreEqual((Array)snapshot, reports);
                CollectionAssert.AreEqual(new[] { "z", "a", "Z", "b", "A", "B", "c" }, ids);
                CollectionAssert.AreEqual(new[] { ("low", 0), ("x", int.MaxValue), ("X", int.MaxValue) }, rules);
                Array.Reverse(reports);
            }
        }

        [Test]
        public void EmptyManifestAndEmptyTable()
        {
            var empty = Evaluate(Pallets, Array.Empty<string>(), Array.Empty<(string,int)>(),
                Array.Empty<(string,string)>()).Plan;
            Assert.IsEmpty(empty.Workshop);
            Assert.IsEmpty(empty.Warehouse);
            Assert.IsEmpty(empty.Review);
            var plan = Evaluate(Pallets, new[] { "A", "a" }, Array.Empty<(string,int)>(),
                new[] { ("A", "x") }).Plan;
            CollectionAssert.AreEqual(new[] { "A" }, plan.Review);
            CollectionAssert.AreEqual(new[] { "a" }, plan.Warehouse);
        }

        [Test]
        public void CargoVerdictPrecedesValidation()
        {
            var unknown = Evaluate(null, null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Status);
            Assert.IsNull(unknown.Plan);
            var incompatible = Evaluate(CargoFit.Feature.None, null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatible.Status);
            Assert.IsNull(incompatible.Plan);
            var invalidFlags = Evaluate((CargoFit.Feature)int.MaxValue, null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, invalidFlags.Status);
            Assert.IsNull(invalidFlags.Plan);
        }

        [Test]
        public void RejectsInvalidDefinitionsAndReports()
        {
            var ids = new[] { "A" };
            var rules = new[] { ("x", 1) };
            var reports = new[] { ("A", "x") };
            Assert.Throws<ArgumentNullException>(() => Evaluate(Pallets, null, rules, reports));
            Assert.Throws<ArgumentNullException>(() => Evaluate(Pallets, ids, null, reports));
            Assert.Throws<ArgumentNullException>(() => Evaluate(Pallets, ids, rules, null));
            Assert.Throws<ArgumentException>(() => Evaluate(Pallets, new[] { " " }, rules, reports));
            Assert.Throws<ArgumentException>(() => Evaluate(Pallets, new[] { "A", "A" }, rules, reports));
            Assert.Throws<ArgumentException>(() => Evaluate(Pallets, ids, new[] { ("", 1) }, reports));
            Assert.Throws<ArgumentException>(() => Evaluate(Pallets, ids, new[] { ("x", 1), ("x", 2) }, reports));
            Assert.Throws<ArgumentOutOfRangeException>(() => Evaluate(Pallets, ids, new[] { ("x", -1) }, reports));
            Assert.Throws<ArgumentException>(() => Evaluate(Pallets, ids, rules, new[] { ("B", "x") }));
            Assert.Throws<ArgumentException>(() => Evaluate(Pallets, ids, rules, new[] { ("", "x") }));
            Assert.Throws<ArgumentException>(() => Evaluate(Pallets, ids, rules, new[] { ("A", " ") }));
        }
    }
}
