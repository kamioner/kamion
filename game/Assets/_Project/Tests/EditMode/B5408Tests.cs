using System.Linq;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.PipeBayOrder;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic rows, slots and simulation minutes.
    public class B5408Tests
    {
        private const CargoFit.Feature P = CargoFit.Feature.Pallets;

        private static Row Shared() => new Row("R", new[]
        {
            new Crate("x", "other"), new Crate("2", "shop"),
            new Crate("1", "shop"), new Crate("y", "other")
        });

        [Test]
        public void SharedBlockerOnceAcrossMidnight()
        {
            var r = Evaluate(P, "shop", new[] { Shared() }, 1, 1439, 1445, 2);
            Assert.AreEqual(CargoFit.Verdict.Compatible, r.Fit);
            Assert.AreEqual(Outcome.Ready, r.Status);
            CollectionAssert.AreEqual(new[] { "x" }, r.Result.TemporaryIds);
            CollectionAssert.AreEqual(new[] { "2", "1" }, r.Result.DeliveryIds);
            Assert.AreEqual(1445L, r.Result.FinishMinute);
        }

        [Test]
        public void OrdinalRowsKeepDoorOrderAndInput()
        {
            var crates = new[] { new Crate("z", "shop"), new Crate("b", "SHOP"), new Crate("a", "shop") };
            var rows = new[] { new Row("a", crates), Shared(), new Row("B", new[] { new Crate("q", "other") }) };
            for (int pass = 0; pass < 2; pass++)
            {
                var r = Evaluate(P | CargoFit.Feature.Refrigeration, "shop", rows, 2, 0, 6, 1);
                CollectionAssert.AreEqual(new[] { "x", "b" }, r.Result.TemporaryIds);
                CollectionAssert.AreEqual(new[] { "x", "2", "1", "z", "b", "a" },
                    r.Result.Extractions.Select(c => c.Id));
                CollectionAssert.AreEqual(new[] { "a", "R", "B" }, rows.Select(row => row.Id));
                CollectionAssert.AreEqual(new[] { "z", "b", "a" }, crates.Select(c => c.Id));
            }
        }

        [Test]
        public void NoTemporarySpaceNeeded()
        {
            var r = Evaluate(P, "shop", new[] { new Row("R", new[] { new Crate("c", "shop") }) },
                0, long.MaxValue - 1, long.MaxValue, 1);
            Assert.AreEqual(0, r.Result.TemporaryIds.Count);
            Assert.AreEqual(long.MaxValue, r.Result.FinishMinute);
        }

        [Test]
        public void FitBeforeValidation()
        {
            void Check(CargoFit.Feature? declared, CargoFit.Verdict expected)
            {
                var r = Evaluate(declared, null, null, -1, -1, -1, -1);
                Assert.AreEqual(expected, r.Fit);
                Assert.IsNull(r.Status);
                Assert.IsNull(r.Result);
            }
            Check(null, CargoFit.Verdict.Unknown);
            Check((CargoFit.Feature)128 | P, CargoFit.Verdict.Unknown);
            Check(CargoFit.Feature.None, CargoFit.Verdict.Incompatible);
            Check(CargoFit.Feature.LooseBulk, CargoFit.Verdict.Incompatible);
        }

        private static void Reject(Outcome expected, Row[] rows, string stop = "shop",
            int slots = 1, long start = 0, long end = 3, long duration = 1)
        {
            var r = Evaluate(P, stop, rows, slots, start, end, duration);
            Assert.AreEqual(expected, r.Status);
            Assert.IsNull(r.Result);
        }

        [Test]
        public void InsufficientSpaceTimeOrMissingStop()
        {
            var rows = new[] { Shared() };
            Reject(Outcome.Infeasible, rows, slots: 0);
            Reject(Outcome.Infeasible, rows, end: 2);
            Reject(Outcome.Infeasible, rows, "missing");
        }

        [Test]
        public void InvalidRangesAndOverflow()
        {
            var rows = new[] { Shared() };
            Reject(Outcome.InvalidData, rows, slots: -1);
            Reject(Outcome.InvalidData, rows, start: -1);
            Reject(Outcome.InvalidData, rows, start: 3);
            Reject(Outcome.InvalidData, rows, start: 4);
            Reject(Outcome.InvalidData, rows, duration: 0);
            Reject(Outcome.InvalidData, rows, duration: long.MaxValue);
            Reject(Outcome.InvalidData, rows, start: long.MaxValue - 2, end: long.MaxValue);
        }

        [Test]
        public void InvalidDefinitionsEvenOutsideAccessPath()
        {
            Reject(Outcome.InvalidData, null);
            Reject(Outcome.InvalidData, new[] { Shared() }, " ");
            Reject(Outcome.InvalidData, new[] { new Row("", Shared().FromDoor) });
            Reject(Outcome.InvalidData, new[] { new Row("A", null) });
            Reject(Outcome.InvalidData, new[] { Shared(), new Row("R", new Crate[0]) });
            Reject(Outcome.InvalidData, new[] { Shared(), new Row("S", new[] { new Crate("y", "other") }) });
            Reject(Outcome.InvalidData, new[] { new Row("A", new[] { new Crate(null, "shop") }) });
            Reject(Outcome.InvalidData, new[] { new Row("A", new[] { new Crate("x", " shop") }) });
        }
    }
}
