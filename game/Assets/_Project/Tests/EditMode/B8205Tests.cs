using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.BerrySetpoint;
using Feature = Game.Gameplay.CargoFit.Feature;
using Verdict = Game.Gameplay.CargoFit.Verdict;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic temperatures in tenths of a degree Celsius.
    public class B8205Tests
    {
        private const Feature Both = Feature.Pallets | Feature.Refrigeration;

        [Test]
        public void CommonRangeIsRepeatableAndPreservesOrder()
        {
            var batches = new[] { new Batch("b", 13, 30), new Batch("B", 17, 26) };
            var result = Select(Both, 2, 40, 5, 28, batches);
            Assert.AreEqual(Verdict.Compatible, result.Fit);
            Assert.AreEqual(Outcome.Selected, result.Status);
            Assert.AreEqual(22, result.SetpointTenths);
            Assert.AreEqual(result, Select(Both, 2, 40, 5, 28, batches));
            Assert.AreEqual("b", batches[0].Id);
            Assert.AreEqual("B", batches[1].Id);
        }

        [Test]
        public void NegativeGridAndLowerTie()
        {
            var batches = new[] { new Batch("a", -20, 0) };
            Assert.AreEqual(-17, Select(Both, -23, 5, 6, -14, batches).SetpointTenths);
            Assert.AreEqual(-11, Select(Both, -23, 5, 6, -13, batches).SetpointTenths);
        }

        [Test]
        public void SharedEndpointMustBeOnGrid()
        {
            var batches = new[] { new Batch("a", -8, 3), new Batch("b", 3, 10) };
            var result = Select(Both, -4, 10, 2, 1, batches);
            Assert.AreEqual(Outcome.Infeasible, result.Status);
            Assert.AreEqual(null, result.SetpointTenths);
            Assert.AreEqual(3, Select(Both, -5, 3, 2, 1, batches).SetpointTenths);
        }

        [Test]
        public void DisjointRangesAndLateInvalidData()
        {
            var a = new Batch("a", 1, 2);
            var b = new Batch("b", 3, 4);
            Assert.AreEqual(Outcome.Infeasible, Select(Both, 0, 5, 1, 2, new[] { a, b }).Status);
            Assert.AreEqual(Outcome.InvalidData, Select(Both, 0, 5, 1, 2, new[] { a, b, a }).Status);
        }

        [Test]
        public void InvalidInputsHaveNoTemperature()
        {
            void Invalid(int max, int step, Batch[] batches)
            {
                var result = Select(Both, 0, max, step, 0, batches);
                Assert.AreEqual(Outcome.InvalidData, result.Status);
                Assert.AreEqual(null, result.SetpointTenths);
            }
            var valid = new[] { new Batch("a", 0, 1) };
            Invalid(-1, 1, valid);
            Invalid(1, 0, valid);
            Invalid(1, -1, valid);
            Invalid(1, 1, null);
            Invalid(1, 1, new Batch[0]);
            Invalid(1, 1, new[] { default(Batch) });
            Invalid(1, 1, new[] { new Batch(" ", 0, 1) });
            Invalid(1, 1, new[] { new Batch("a", 1, 0) });
        }

        [Test]
        public void CargoFitPrecedesValidation()
        {
            void Blocked(Feature? declared, Verdict expected)
            {
                var result = Select(declared, 1, 0, 0, 0, null);
                Assert.AreEqual(expected, result.Fit);
                Assert.AreEqual(null, result.Status);
                Assert.AreEqual(null, result.SetpointTenths);
            }
            Blocked(null, Verdict.Unknown);
            Blocked((Feature)8, Verdict.Unknown);
            Blocked(Feature.None, Verdict.Incompatible);
            Blocked(Feature.Pallets, Verdict.Incompatible);
            Blocked(Feature.Refrigeration, Verdict.Incompatible);
        }

        [Test]
        public void FullIntegerSpanAndOutsideReference()
        {
            const int lo = int.MinValue, hi = int.MaxValue;
            var batches = new[] { new Batch("a", lo, hi) };
            Assert.AreEqual(hi - 1, Select(Both, lo, hi, hi, hi, batches).SetpointTenths);
            Assert.AreEqual(hi, Select(Both, lo, hi, 1, hi, batches).SetpointTenths);
            Assert.AreEqual(hi, Select(Both, hi, hi, hi, lo, batches).SetpointTenths);
            Assert.AreEqual(lo, Select(Both, lo, lo, 1, hi, batches).SetpointTenths);
        }
    }
}
