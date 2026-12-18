using System;
using NUnit.Framework;
using Game.Gameplay;
using Sample = Game.Gameplay.SeedlingProbe.Sample;
using Feature = Game.Gameplay.CargoFit.Feature;
using Verdict = Game.Gameplay.CargoFit.Verdict;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic trips and measurements.
    public class B5811Tests
    {
        private static void Check(long start, long end, int threshold, long age,
            long below, long missing, params Sample[] samples)
        {
            var result = SeedlingProbe.Evaluate(Feature.Pallets | Feature.Refrigeration,
                start, end, threshold, age, samples);
            Assert.AreEqual(Verdict.Compatible, result.Status);
            Assert.IsTrue(result.Result.HasValue);
            Assert.AreEqual(below, result.Result.Value.BelowMinutes);
            Assert.AreEqual(missing, result.Result.Value.MissingMinutes);
        }

        [Test]
        public void AcrossMidnightIncludesLeadingInternalAndTrailingGaps()
        {
            Check(1430, 1460, 500, 6, 9, 15, new Sample("a", 1432, 499),
                new Sample("b", 1435, 500), new Sample("c", 1448, 0));
        }

        [Test]
        public void Boundaries()
        {
            Check(0, 9, 0, 2, 0, 9);
            Check(4, 4, 0, 1, 0, 0, new Sample("a", 4, 0));
            Check(0, 10, 1000, 5, 5, 0, new Sample("a", 0, 999),
                new Sample("b", 5, 1000), new Sample("c", 10, 0));
            Check(0, long.MaxValue, 1, long.MaxValue, long.MaxValue - 1, 1,
                new Sample("a", 1, 0));
        }

        [Test]
        public void OrdinalTiesAndRepeatedCallsPreserveInput()
        {
            var data = new[] { new Sample("a", 0, 0), new Sample("Z", 0, 600) };
            var original = (Sample[])data.Clone();
            Check(0, 4, 500, 5, 4, 0, data);
            Check(0, 4, 500, 5, 4, 0, data);
            CollectionAssert.AreEqual(original, data);
            Check(0, 4, 500, 5, 4, 0, data[1], data[0]);
        }

        [Test]
        public void CargoGatePrecedesValidation()
        {
            void Blocked(Feature? declared, Verdict expected)
            {
                var result = SeedlingProbe.Evaluate(declared, -1, 0, -1, 0, null);
                Assert.AreEqual(expected, result.Status);
                Assert.IsFalse(result.Result.HasValue);
            }
            Blocked(null, Verdict.Unknown);
            Blocked((Feature)128, Verdict.Unknown);
            Blocked(Feature.None, Verdict.Incompatible);
            Blocked(Feature.LooseBulk, Verdict.Incompatible);
        }

        [Test]
        public void RejectsInvalidParameters()
        {
            void Invalid(long start, long end, int threshold, long age)
            {
                Assert.Throws<ArgumentOutOfRangeException>(() => SeedlingProbe.Evaluate(
                    Feature.Pallets, start, end, threshold, age, Array.Empty<Sample>()));
            }
            Invalid(-1, 0, 1, 1);
            Invalid(3, 2, 1, 1);
            Invalid(0, 1, -1, 1);
            Invalid(0, 1, 1001, 1);
            Invalid(0, 1, 1, 0);
            Invalid(0, 1, 1, -1);
            Assert.Throws<ArgumentNullException>(() =>
                SeedlingProbe.Evaluate(Feature.Pallets, 0, 1, 1, 1, null));
        }

        [Test]
        public void RejectsInvalidSamples()
        {
            void Invalid(params Sample[] data)
            {
                Assert.Catch<ArgumentException>(() =>
                    SeedlingProbe.Evaluate(Feature.Pallets, 1, 5, 1, 1, data));
            }
            Invalid(new Sample(null, 1, 0));
            Invalid(new Sample(" ", 1, 0));
            Invalid(new Sample("a", 1, 0), new Sample("a", 2, 1));
            Invalid(new Sample("b", 2, 1), new Sample("a", 1, 0));
            Invalid(new Sample("a", 0, 0));
            Invalid(new Sample("a", 6, 0));
            Invalid(new Sample("a", 2, -1));
            Invalid(new Sample("a", 2, 1001));
        }
    }
}
