using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.PipeBenchQueue;

namespace Game.Tests.EditMode
{
    // All scenario values are WORKING_VALUE.
    public class B5411Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        private static Bench B(string id, long open = 1435, long close = 1450) =>
            new Bench(id, open, close, 2000, 50000);
        private static Crate C(string id, long arrival = 1435, long duration = 5) =>
            new Crate(id, arrival, duration, 2000, 50000);

        [Test]
        public void SimultaneousReleaseUsesOrdinalIdAndUpdatesBothBenches()
        {
            var benches = new[] { B("a"), B("Z") };
            var crates = new[] { C("D", 1437), C("a"), C("C", 1436), C("Z") };
            var plan = Plan(Pallets | CargoFit.Feature.Refrigeration, benches, crates);
            Assert.AreEqual(CargoFit.Verdict.Compatible, plan.Status);
            var rows = plan.Result.Entries;
            Assert.AreEqual(0, plan.Result.UnservedCount);
            Assert.AreEqual(4, rows.Count);
            Assert.AreEqual("Z", rows[0].Crate.Id);
            Assert.AreEqual("Z", rows[0].BenchId);
            Assert.AreEqual("a", rows[1].BenchId);
            Assert.AreEqual(1440L, rows[1].EndMinute);
            Assert.AreEqual("C", rows[2].Crate.Id);
            Assert.AreEqual("Z", rows[2].BenchId);
            Assert.AreEqual(1440L, rows[2].StartMinute);
            Assert.AreEqual(4L, rows[2].WaitMinutes);
            Assert.AreEqual("a", rows[3].BenchId);
            Assert.AreEqual(3L, rows[3].WaitMinutes);
            Assert.AreEqual(1445L, rows[3].EndMinute);
        }

        [Test]
        public void EarliestFeasibleWindowWinsAndCloseIsExclusive()
        {
            var result = Plan(Pallets, new[] { B("A", 10, 20), B("B", 0, 4), B("C", 3, 8) },
                new[] { C("1", 0), C("2", 1, 11), C("3", 2, 10), C("4", 20, 1) }).Result;
            Assert.AreEqual("C", result.Entries[0].BenchId);
            Assert.AreEqual(3L, result.Entries[0].WaitMinutes);
            Assert.AreEqual(8L, result.Entries[0].EndMinute);
            Assert.AreEqual(2, result.UnservedCount);
            Assert.IsNull(result.Entries[1].BenchId);
            Assert.IsNull(result.Entries[1].WaitMinutes);
            Assert.AreEqual(10L, result.Entries[2].StartMinute);
            Assert.AreEqual(20L, result.Entries[2].EndMinute);
            Assert.IsNull(result.Entries[3].StartMinute);
            Assert.IsNull(result.Entries[3].EndMinute);
        }

        [Test]
        public void LengthAndMassLimitsAreInclusive()
        {
            var rows = Plan(Pallets, new[] { B("B"), new Bench("A", 0, 1500, 1999, 50000) },
                new[] { new Crate("1", 0, 1, 2001, 1), new Crate("2", 0, 1, 1, 50001), C("3") }).Result.Entries;
            Assert.IsNull(rows[0].BenchId);
            Assert.IsNull(rows[1].BenchId);
            Assert.AreEqual("B", rows[2].BenchId);
            Assert.AreEqual(0L, rows[2].WaitMinutes);
        }

        [Test]
        public void NoBenchesAndEmptyDeliveryAreValid()
        {
            Assert.AreEqual(1, Plan(Pallets, Array.Empty<Bench>(), new[] { C("x") }).Result.UnservedCount);
            Assert.AreEqual(0, Plan(Pallets, new[] { B("x") }, Array.Empty<Crate>()).Result.Entries.Count);
        }

        [Test]
        public void EndNeverWraps()
        {
            const long end = long.MaxValue;
            var result = Plan(Pallets, new[] { B("X", end - 1, end) },
                new[] { C("A", end - 1, 2), C("B", end - 1, 1) }).Result;
            Assert.AreEqual(1, result.UnservedCount);
            Assert.IsNull(result.Entries[0].EndMinute);
            Assert.AreEqual(end, result.Entries[1].EndMinute);
        }

        [Test]
        public void FreightVerdictPrecedesValidation()
        {
            var unknown = Plan(null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Status);
            Assert.IsNull(unknown.Result);
            var invalidBits = Plan((CargoFit.Feature)9, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, invalidBits.Status);
            Assert.IsNull(invalidBits.Result);
            var missing = Plan(CargoFit.Feature.None, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, missing.Status);
            Assert.IsNull(missing.Result);
        }

        [Test]
        public void InvalidDefinitionsAreRejected()
        {
            var benches = new[] { B("A") };
            var crates = new[] { C("A") };
            Assert.Throws<ArgumentNullException>(() => Plan(Pallets, null, crates));
            Assert.Throws<ArgumentNullException>(() => Plan(Pallets, benches, null));
            Assert.Throws<ArgumentException>(() => Plan(Pallets, new[] { B("A"), B("A") }, crates));
            Assert.Throws<ArgumentException>(() => Plan(Pallets, benches, new[] { C("A"), C("A") }));
            foreach (var b in new[] { B(null), B(" A"), B("A", -1), B("A", 1, 1), B("A", 2, 1),
                new Bench("A", 0, 1, 0, 1), new Bench("A", 0, 1, 1, -1) })
                Assert.Throws<ArgumentException>(() => Plan(Pallets, new[] { b }, crates));
            foreach (var c in new[] { C(" "), C(""), C("A", -1), C("A", 0, 0), C("A", 0, -1),
                new Crate("A", 0, 1, -1, 1), new Crate("A", 0, 1, 1, 0) })
                Assert.Throws<ArgumentException>(() => Plan(Pallets, benches, new[] { c }));
        }

        [Test]
        public void RepeatedPlansPreserveInputAndArrivalOrderEvenWhenStartsDiffer()
        {
            var benches = new[] { B("B"), new Bench("A", 0, 1450, 1, 1) };
            var crates = new[] { new Crate("A", 2, 1, 1, 1), C("B", 1) };
            var first = Plan(Pallets, benches, crates).Result;
            var second = Plan(Pallets, benches, crates).Result;
            Assert.AreEqual("B", benches[0].Id);
            Assert.AreEqual("A", crates[0].Id);
            Assert.AreEqual(1435L, first.Entries[0].StartMinute);
            Assert.AreEqual(2L, first.Entries[1].StartMinute);
            Assert.AreEqual(first.Entries[0], second.Entries[0]);
            Assert.AreEqual(first.Entries[1], second.Entries[1]);
        }
    }
}
