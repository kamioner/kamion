using System;
using System.Collections.Generic;
using NUnit.Framework;
using Game.Gameplay;
using Feature = Game.Gameplay.CargoFit.Feature;
using Verdict = Game.Gameplay.CargoFit.Verdict;
using Outcome = Game.Gameplay.IceCreamSensorPair.Outcome;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: all sample minutes, temperatures and tolerances.
    public class B3110Tests
    {
        private const Feature Both = Feature.Pallets | Feature.Refrigeration;

        [Test]
        public void ChecksFitBeforeReadingInputs()
        {
            Check(null, Verdict.Unknown);
            Check(Feature.None, Verdict.Incompatible);
            Check(Feature.Pallets, Verdict.Incompatible);
            Check(Feature.Refrigeration, Verdict.Incompatible);
            Check(Feature.LooseBulk, Verdict.Incompatible);

            void Check(Feature? declared, Verdict expected)
            {
                Verify(IceCreamSensorPair.Compare(declared, null, null, -1), expected, Outcome.Skipped);
            }
        }

        [Test]
        public void SortsBothOutputsWithoutChangingInputs()
        {
            var a = new[] { (9L, -1800), (7L, -1700), (3L, -1800), (1L, -1800) };
            var b = new[] { (3L, -1750), (2L, -1700), (1L, -1851), (9L, -1749) };
            var originalA = a.Clone();
            var originalB = b.Clone();
            Verify(IceCreamSensorPair.Compare(Both, a, b, 50), Verdict.Compatible,
                Outcome.Success, new long[] { 1, 9 }, new long[] { 2, 7 });
            CollectionAssert.AreEqual(originalA, a);
            CollectionAssert.AreEqual(originalB, b);
        }

        [Test]
        public void EqualityIsSafeEvenAtExtremeTemperatures()
        {
            var a = new[] { (long.MaxValue, int.MinValue) };
            var b = new[] { (long.MaxValue, int.MaxValue) };
            Verify(IceCreamSensorPair.Compare(Both, a, b, 4294967295L), Verdict.Compatible, Outcome.Success);
            Verify(IceCreamSensorPair.Compare(Both, a, b, 4294967294L), Verdict.Compatible,
                Outcome.Success, new[] { long.MaxValue });
        }

        [Test]
        public void NoCommonMinuteKeepsUnpairedMinutes()
        {
            var empty = Array.Empty<(long, int)>();
            Verify(IceCreamSensorPair.Compare(Both, empty, empty, 0), Verdict.Compatible, Outcome.NoSolution);
            Verify(IceCreamSensorPair.Compare(Both, new[] { (1L, 0) }, new[] { (0L, 0) }, 0),
                Verdict.Compatible, Outcome.NoSolution, null, new long[] { 0, 1 });
        }

        [Test]
        public void RejectsInvalidInputWithoutPartialResults()
        {
            var valid = new[] { (0L, -1800) };
            var duplicate = new[] { (0L, -1700), (1L, 0), (0L, -1700) };
            Reject(duplicate, valid);
            Reject(valid, duplicate);
            Reject(null, valid);
            Reject(valid, null);
            Reject(new[] { (-1L, 0) }, valid);
            Reject(valid, valid, -1);

            void Reject((long, int)[] a, (long, int)[] b, long tolerance = 0)
            {
                Verify(IceCreamSensorPair.Compare(Both, a, b, tolerance), Verdict.Compatible, Outcome.InvalidInput);
            }
        }

        private static void Verify((Verdict Fit, Outcome Status, IReadOnlyList<long> AlarmMinutes,
            IReadOnlyList<long> UnpairedMinutes) result, Verdict fit, Outcome status,
            long[] alarms = null, long[] unpaired = null)
        {
            Assert.AreEqual(fit, result.Fit);
            Assert.AreEqual(status, result.Status);
            CollectionAssert.AreEqual(alarms ?? Array.Empty<long>(), result.AlarmMinutes);
            CollectionAssert.AreEqual(unpaired ?? Array.Empty<long>(), result.UnpairedMinutes);
        }
    }
}
