using NUnit.Framework;
using Game.Gameplay;
using R = Game.Gameplay.ParquetStaging.Reservation;
using S = Game.Gameplay.ParquetStaging.Status;
using F = Game.Gameplay.CargoFit.Feature;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: all scenario data below.
    public class B4909Tests
    {
        static void NoPlan(S expected, F? declared, long capacity, params R[] rows)
        {
            var result = ParquetStaging.Evaluate(declared, capacity, rows);
            Assert.AreEqual(expected, result.Status);
            Assert.IsNull(result.Peak);
            Assert.IsNull(result.FirstOverload);
        }

        [Test]
        public void CargoFitPrecedesValidation()
        {
            NoPlan(S.Unknown, null, -1, null);
            NoPlan(S.Unknown, (F)8, 1);
            NoPlan(S.Incompatible, F.None, -1, null);
            NoPlan(S.Incompatible, F.Refrigeration, 1);
        }

        [Test]
        public void ExchangeAtMidnightFitsExactly()
        {
            var rows = new[] { new R("a", 1440, long.MaxValue, long.MaxValue),
                               new R("A", 0, 1440, long.MaxValue) };
            var result = ParquetStaging.Evaluate(F.Pallets | F.Refrigeration, long.MaxValue, rows);
            Assert.AreEqual(S.Feasible, result.Status);
            Assert.AreEqual(long.MaxValue, result.Peak);
            Assert.IsNull(result.FirstOverload);
        }

        [Test]
        public void LaterPeakDoesNotChangeFirstContinuousOverload()
        {
            var rows = new[] { new R("later", 9, 12, 10), new R("base", 0, 12, 2),
                               new R("one", 2, 5, 1), new R("extra", 3, 4, 3),
                               new R("two", 5, 7, 2) };
            var copy = (R[])rows.Clone();
            var result = ParquetStaging.Evaluate(F.Pallets, 2, rows);
            Assert.AreEqual(S.Infeasible, result.Status);
            Assert.AreEqual(12L, result.Peak);
            var first = result.FirstOverload.Value;
            Assert.AreEqual(2L, first.FromMinute);
            Assert.AreEqual(7L, first.ToMinute);
            Assert.AreEqual(4L, first.MaxShortage);
            Assert.AreEqual(result, ParquetStaging.Evaluate(F.Pallets, 2, rows));
            CollectionAssert.AreEqual(copy, rows);
        }

        [Test]
        public void ZeroCapacityOnlyFitsEmptyRoom()
        {
            var empty = ParquetStaging.Evaluate(F.Pallets, 0, new R[0]);
            Assert.AreEqual(S.Feasible, empty.Status);
            Assert.AreEqual(0L, empty.Peak);
            Assert.IsNull(empty.FirstOverload);
            var full = ParquetStaging.Evaluate(F.Pallets, 0, new[] { new R("a", 0, 1, 1) });
            Assert.AreEqual(S.Infeasible, full.Status);
            Assert.AreEqual(1L, full.FirstOverload.Value.MaxShortage);
            Assert.AreEqual(1L, full.FirstOverload.Value.ToMinute);
        }

        [Test]
        public void RejectsInvalidDefinitions()
        {
            NoPlan(S.InvalidData, F.Pallets, -1);
            NoPlan(S.InvalidData, F.Pallets, 1, null);
            NoPlan(S.InvalidData, F.Pallets, 1, new R(null, 0, 1, 1));
            NoPlan(S.InvalidData, F.Pallets, 1, new R(" ", 0, 1, 1));
            NoPlan(S.InvalidData, F.Pallets, 1, new R("a", 0, 1, 1), new R("a", 1, 2, 1));
            NoPlan(S.InvalidData, F.Pallets, 1, new R("a", -1, 1, 1));
            NoPlan(S.InvalidData, F.Pallets, 1, new R("a", 1, 1, 1));
            NoPlan(S.InvalidData, F.Pallets, 1, new R("a", 2, 1, 1));
            NoPlan(S.InvalidData, F.Pallets, 1, new R("a", 0, 1, 0));
            NoPlan(S.InvalidData, F.Pallets, 1, new R("a", 0, 1, -1));
        }

        [Test]
        public void OverflowAtBoundaryOrDuringOverlapInvalidatesWholeResult()
        {
            var big = new R("big", 1, 5, long.MaxValue);
            NoPlan(S.InvalidData, F.Pallets, 1, big, new R("a", 1, 2, 1));
            NoPlan(S.InvalidData, F.Pallets, 1, big, new R("a", 2, 3, 1));
        }
    }
}
