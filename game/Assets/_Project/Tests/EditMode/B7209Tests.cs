using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.VeloPartsCutoff;

namespace Game.Tests.EditMode
{
    // B-7209. All example times and IDs are WORKING_VALUE.
    public class B7209Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void OneStandAcrossMidnight()
        {
            var queue = new[] { new Repair("r2", 12), new Repair("r1", 8) };
            var branches = new[] {
                new Branch("C", 1480, 20, 10, queue),
                new Branch("B", 1470, 20, 10, queue),
                new Branch("A", 1465, 20, 10, queue)
            };
            var run = Evaluate(Pallets | CargoFit.Feature.Refrigeration, 1420, branches);
            Assert.AreEqual(CargoFit.Verdict.Compatible, run.Status);
            Assert.AreEqual(3, run.Results.Count);
            var first = run.Results[0];
            Assert.AreEqual("A", first.BranchId);
            Assert.AreEqual(1415L, first.LatestDepartureMinute);
            Assert.AreEqual(-5L, first.SlackMinutes);
            Assert.IsFalse(first.CanMakeIt);
            Assert.AreEqual(0L, run.Results[1].SlackMinutes);
            Assert.IsTrue(run.Results[1].CanMakeIt);
            Assert.AreEqual(10L, run.Results[2].SlackMinutes);
            Assert.IsTrue(run.Results[2].CanMakeIt);
            Assert.AreEqual("C", branches[0].Id);
            Assert.AreEqual("r2", queue[0].Id);
            Assert.AreEqual("r1", queue[1].Id);
        }

        [Test]
        public void EqualDeadlinesUseOrdinalIdsOnEveryRun()
        {
            var a = new Branch("a", 0, 1, 0, Array.Empty<Repair>());
            var z = new Branch("Z", 0, 0, 1, Array.Empty<Repair>());
            foreach (var input in new[] { new[] { a, z }, new[] { z, a }, new[] { a, z } })
            {
                var rows = Evaluate(Pallets, 0, input).Results;
                Assert.AreEqual("Z", rows[0].BranchId);
                Assert.AreEqual("a", rows[1].BranchId);
                Assert.AreEqual(-1L, rows[0].SlackMinutes);
                Assert.IsFalse(rows[0].CanMakeIt);
            }
        }

        [Test]
        public void CargoFitPrecedesValidation()
        {
            foreach (var declared in new CargoFit.Feature?[] { null, (CargoFit.Feature)128, CargoFit.Feature.None })
            {
                var run = Evaluate(declared, -1, null);
                Assert.AreEqual(declared == CargoFit.Feature.None
                    ? CargoFit.Verdict.Incompatible : CargoFit.Verdict.Unknown, run.Status);
                Assert.AreEqual(0, run.Results.Count);
            }
        }

        [Test]
        public void MissingAndDuplicateDefinitions()
        {
            var r = new Repair("r", 1);
            var b = new Branch("b", 1, 0, 0, new[] { r });
            Assert.Throws<ArgumentException>(() => Evaluate(Pallets, 0, null));
            Assert.Throws<ArgumentException>(() => Evaluate(Pallets, 0, Array.Empty<Branch>()));
            Assert.Throws<ArgumentException>(() => Evaluate(Pallets, 0, new Branch[] { null }));
            Assert.Throws<ArgumentException>(() => Evaluate(Pallets, 0, new[] { b, b }));
            Assert.Throws<ArgumentException>(() => Check(new Branch(" ", 1, 0, 0, new[] { r })));
            Assert.Throws<ArgumentException>(() => Check(new Branch("b", 1, 0, 0, null)));
            Assert.Throws<ArgumentException>(() => Check(new Branch("b", 1, 0, 0, new[] { r, r })));
            Assert.Throws<ArgumentException>(() => Check(new Branch("b", 1, 0, 0, new[] { new Repair(null, 1) })));
        }

        private static void Check(Branch branch) => Evaluate(Pallets, 0, new[] { branch });

        [Test]
        public void InvalidTimes()
        {
            var q = Array.Empty<Repair>();
            Assert.Throws<ArgumentOutOfRangeException>(() => Evaluate(Pallets, -1, new[] { new Branch("b", 0, 0, 0, q) }));
            Assert.Throws<ArgumentOutOfRangeException>(() => Check(new Branch("b", -1, 0, 0, q)));
            Assert.Throws<ArgumentOutOfRangeException>(() => Check(new Branch("b", 0, -1, 0, q)));
            Assert.Throws<ArgumentOutOfRangeException>(() => Check(new Branch("b", 0, 0, -1, q)));
            Assert.Throws<ArgumentOutOfRangeException>(() => Check(new Branch("b", 0, 0, 0, new[] { new Repair("r", 0) })));
        }

        [Test]
        public void DeadlineAndSlackCannotWrap()
        {
            var q = new[] { new Repair("r", long.MaxValue) };
            var limit = new Branch("b", 0, 1, 0, q);
            Assert.AreEqual(long.MinValue, Evaluate(Pallets, 0, new[] { limit }).Results[0].SlackMinutes);
            Assert.Throws<OverflowException>(() => Evaluate(Pallets, 1, new[] { limit }));
            Assert.Throws<OverflowException>(() => Check(new Branch("b", 0, 2, 0, q)));
        }
    }
}
