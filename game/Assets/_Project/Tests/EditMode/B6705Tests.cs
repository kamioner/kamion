using System;
using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.BowlingShoePairs;
using Feature = Game.Gameplay.CargoFit.Feature;
using Verdict = Game.Gameplay.CargoFit.Verdict;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: sample sizes and quantities.
    public class B6705Tests
    {
        private const Feature Pallets = Feature.Pallets;

        private static void Verify(Balance row, string id, long pairs, long missing, long left, long right)
        {
            Assert.AreEqual(id, row.SizeId);
            Assert.AreEqual(pairs, row.Pairs);
            Assert.AreEqual(missing, row.MissingPairs);
            Assert.AreEqual(left, row.LeftRemaining);
            Assert.AreEqual(right, row.RightRemaining);
        }

        [Test]
        public void CapsAtOrderAndReportsExcessLeftAndAbsentSize()
        {
            var result = Check(Pallets | Feature.Refrigeration,
                new[] { ("42", 2L), ("40", 3L), ("41", 4L) },
                new[] { ("41", 5L, 2L), ("40", 4L, 6L), ("43", 1L, 2L) });
            Assert.AreEqual(Verdict.Compatible, result.Status);
            Assert.AreEqual(4, result.Results.Count);
            Verify(result.Results[0], "40", 3, 0, 1, 3);
            Verify(result.Results[1], "41", 2, 2, 3, 0);
            Verify(result.Results[2], "42", 0, 2, 0, 0);
            Verify(result.Results[3], "43", 0, 0, 1, 2);
        }

        [Test]
        public void KeepsOrdinalSizesSeparateAndInputsUnchanged()
        {
            var orders = new[] { ("a", 1L), ("Z", 1L) };
            var stock = new[] { ("a", 1L, 0L), ("Z", 0L, 1L) };
            for (int i = 0; i < 2; i++)
            {
                var rows = Check(Pallets, orders, stock).Results;
                Verify(rows[0], "Z", 0, 1, 0, 1);
                Verify(rows[1], "a", 0, 1, 1, 0);
                Assert.AreEqual(("a", 1L), orders[0]);
                Assert.AreEqual(("Z", 1L), orders[1]);
                Assert.AreEqual(("a", 1L, 0L), stock[0]);
                Assert.AreEqual(("Z", 0L, 1L), stock[1]);
            }
        }

        [Test]
        public void HandlesMaximumCountsWithoutSummingStock()
        {
            const long max = long.MaxValue;
            var rows = Check(Pallets, new[] { ("A", max), ("B", 0L) },
                new[] { ("A", max, max), ("B", max, max) }).Results;
            Verify(rows[0], "A", max, 0, 0, 0);
            Verify(rows[1], "B", 0, 0, max, max);
        }

        [Test]
        public void SkipsOperationForUnknownOrIncompatibleTruck()
        {
            foreach (Feature? declaration in new Feature?[] { null, (Feature)8, Feature.None })
            {
                var result = Check(declaration, null, null);
                Assert.AreEqual(declaration == Feature.None ? Verdict.Incompatible : Verdict.Unknown, result.Status);
                Assert.IsNull(result.Results);
            }
        }

        [Test]
        public void RejectsInvalidDefinitions()
        {
            var orders = new[] { ("40", 1L) };
            var stock = new[] { ("40", 1L, 1L) };
            Assert.Throws<ArgumentNullException>(() => Check(Pallets, null, stock));
            Assert.Throws<ArgumentNullException>(() => Check(Pallets, orders, null));
            Assert.Throws<ArgumentException>(() => Check(Pallets, new[] { (" ", 1L) }, stock));
            Assert.Throws<ArgumentException>(() => Check(Pallets, orders, new[] { ("", 1L, 1L) }));
            Assert.Throws<ArgumentException>(() => Check(Pallets, new[] { orders[0], orders[0] }, stock));
            Assert.Throws<ArgumentException>(() => Check(Pallets, orders, new[] { stock[0], stock[0] }));
            Assert.Throws<ArgumentOutOfRangeException>(() => Check(Pallets, new[] { ("40", -1L) }, stock));
            Assert.Throws<ArgumentOutOfRangeException>(() => Check(Pallets, orders, new[] { ("40", -1L, 0L) }));
            Assert.Throws<ArgumentOutOfRangeException>(() => Check(Pallets, orders, new[] { ("40", 0L, -1L) }));
        }
    }
}
