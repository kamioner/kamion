using NUnit.Framework;
using Game.Gameplay;
using F = Game.Gameplay.CargoFit.Feature;
using M = Game.Gameplay.BerryPrecool.Measurement;
using O = Game.Gameplay.BerryPrecool.Outcome;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: fictional measurements and cooling requirements.
    public sealed class B6805Tests
    {
        const F Both = F.Pallets | F.Refrigeration;

        static void Expect(BerryPrecool.Result result, O status, long? minute = null, params F[] missing)
        {
            Assert.AreEqual(status, result.Status);
            Assert.AreEqual(minute, result.ReadyMinute);
            CollectionAssert.AreEqual(missing, result.Missing);
        }

        [Test]
        public void FirstFinishInsideIntervalIsRepeatableAndPreservesOrder()
        {
            var data = new[] { new M("a", 1440, 1450, 40), new M("A", 1437, 1440, -5),
                new M("later", 1500, 1520, 10) };
            var original = (M[])data.Clone();
            for (int i = 0; i < 2; i++)
                Expect(BerryPrecool.Evaluate(Both | F.LooseBulk, -5, 40, 8, data), O.Ready, 1445);
            CollectionAssert.AreEqual(original, data);
        }

        [Test]
        public void ExactEndBeforeDeviationCounts()
        {
            Expect(BerryPrecool.Evaluate(Both, 20, 20, 5,
                new[] { new M("a", 0, 5, 20), new M("b", 5, 6, 21) }), O.Ready, 5);
        }

        [Test]
        public void GapRestartsClock()
        {
            Expect(BerryPrecool.Evaluate(Both, 10, 20, 5,
                new[] { new M("a", 0, 4, 10), new M("b", 5, 12, 20) }), O.Ready, 10);
        }

        [Test]
        public void OneTenthOutsideEitherLimitBreaksContinuity()
        {
            foreach (int temp in new[] { 9, 21 })
                Expect(BerryPrecool.Evaluate(Both, 10, 20, 5, new[] {
                    new M("a", 0, 4, 10), new M("b", 4, 5, temp), new M("c", 5, 9, 20)
                }), O.Infeasible);
        }

        [Test]
        public void OverlapEvenAfterSuccessInvalidatesHistory()
        {
            foreach (long start in new long[] { 0, 9 })
                Expect(BerryPrecool.Evaluate(Both, 10, 20, 2,
                    new[] { new M("a", 0, 10, 10), new M("b", start, 11, 20) }), O.InvalidData);
        }

        [Test]
        public void InvalidMeasurements()
        {
            foreach (var bad in new[] { default(M), new M(" ", 1, 2, 0), new M("x", 1, 2, 0),
                new M("y", -1, 0, 0), new M("y", 1, 1, 0), new M("y", 3, 2, 0) })
                Expect(BerryPrecool.Evaluate(Both, 0, 1, 1,
                    new[] { new M("x", 0, 1, 0), bad }), O.InvalidData);
        }

        [Test]
        public void EmptyHistoryDiffersFromInvalidRequest()
        {
            var empty = new M[0];
            Expect(BerryPrecool.Evaluate(Both, 0, 1, 1, empty), O.Infeasible);
            Expect(BerryPrecool.Evaluate(Both, 0, 1, 1, null), O.InvalidData);
            Expect(BerryPrecool.Evaluate(Both, 1, 0, 1, empty), O.InvalidData);
            Expect(BerryPrecool.Evaluate(Both, 0, 1, 0, empty), O.InvalidData);
            Expect(BerryPrecool.Evaluate(Both, 0, 1, -1, empty), O.InvalidData);
        }

        [Test]
        public void TimeCannotWrap()
        {
            var last = new[] { new M("a", long.MaxValue - 1, long.MaxValue, 0) };
            Expect(BerryPrecool.Evaluate(Both, 0, 0, 1, last), O.Ready, long.MaxValue);
            Expect(BerryPrecool.Evaluate(Both, 0, 0, long.MaxValue, last), O.Infeasible);
        }

        [Test]
        public void CargoFitPrecedesValidationAndForwardsMissingFeatures()
        {
            Expect(BerryPrecool.Evaluate(null, 0, 0, 1, null), O.Unknown);
            Expect(BerryPrecool.Evaluate((F)8, 0, 0, 1, null), O.Unknown);
            Expect(BerryPrecool.Evaluate(F.Pallets, 0, 0, 1, null), O.Incompatible, null, F.Refrigeration);
            Expect(BerryPrecool.Evaluate(F.Refrigeration, 0, 0, 1, null), O.Incompatible, null, F.Pallets);
            Expect(BerryPrecool.Evaluate(F.None, 0, 0, 1, null), O.Incompatible, null, F.Pallets, F.Refrigeration);
        }
    }
}
