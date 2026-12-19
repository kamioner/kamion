using System;

using Game.Gameplay;
using static Game.Gameplay.BowlingShoePairs;
using Feature = Game.Gameplay.CargoFit.Feature;
using Verdict = Game.Gameplay.CargoFit.Verdict;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: sample sizes and quantities.
    public class OfflineCases
    {
        private const Feature Pallets = Feature.Pallets;

        private static void Verify(Balance row, string id, long pairs, long missing, long left, long right)
        {
            Offline.AreEqual(id, row.SizeId);
            Offline.AreEqual(pairs, row.Pairs);
            Offline.AreEqual(missing, row.MissingPairs);
            Offline.AreEqual(left, row.LeftRemaining);
            Offline.AreEqual(right, row.RightRemaining);
        }

        
        public void CapsAtOrderAndReportsExcessLeftAndAbsentSize()
        {
            var result = Check(Pallets | Feature.Refrigeration,
                new[] { ("42", 2L), ("40", 3L), ("41", 4L) },
                new[] { ("41", 5L, 2L), ("40", 4L, 6L), ("43", 1L, 2L) });
            Offline.AreEqual(Verdict.Compatible, result.Status);
            Offline.AreEqual(4, result.Results.Count);
            Verify(result.Results[0], "40", 3, 0, 1, 3);
            Verify(result.Results[1], "41", 2, 2, 3, 0);
            Verify(result.Results[2], "42", 0, 2, 0, 0);
            Verify(result.Results[3], "43", 0, 0, 1, 2);
        }

        
        public void KeepsOrdinalSizesSeparateAndInputsUnchanged()
        {
            var orders = new[] { ("a", 1L), ("Z", 1L) };
            var stock = new[] { ("a", 1L, 0L), ("Z", 0L, 1L) };
            for (int i = 0; i < 2; i++)
            {
                var rows = Check(Pallets, orders, stock).Results;
                Verify(rows[0], "Z", 0, 1, 0, 1);
                Verify(rows[1], "a", 0, 1, 1, 0);
                Offline.AreEqual(("a", 1L), orders[0]);
                Offline.AreEqual(("Z", 1L), orders[1]);
                Offline.AreEqual(("a", 1L, 0L), stock[0]);
                Offline.AreEqual(("Z", 0L, 1L), stock[1]);
            }
        }

        
        public void HandlesMaximumCountsWithoutSummingStock()
        {
            const long max = long.MaxValue;
            var rows = Check(Pallets, new[] { ("A", max), ("B", 0L) },
                new[] { ("A", max, max), ("B", max, max) }).Results;
            Verify(rows[0], "A", max, 0, 0, 0);
            Verify(rows[1], "B", 0, 0, max, max);
        }

        
        public void SkipsOperationForUnknownOrIncompatibleTruck()
        {
            foreach (Feature? declaration in new Feature?[] { null, (Feature)8, Feature.None })
            {
                var result = Check(declaration, null, null);
                Offline.AreEqual(declaration == Feature.None ? Verdict.Incompatible : Verdict.Unknown, result.Status);
                Offline.IsNull(result.Results);
            }
        }

        
        public void RejectsInvalidDefinitions()
        {
            var orders = new[] { ("40", 1L) };
            var stock = new[] { ("40", 1L, 1L) };
            Offline.Throws<ArgumentNullException>(() => Check(Pallets, null, stock));
            Offline.Throws<ArgumentNullException>(() => Check(Pallets, orders, null));
            Offline.Throws<ArgumentException>(() => Check(Pallets, new[] { (" ", 1L) }, stock));
            Offline.Throws<ArgumentException>(() => Check(Pallets, orders, new[] { ("", 1L, 1L) }));
            Offline.Throws<ArgumentException>(() => Check(Pallets, new[] { orders[0], orders[0] }, stock));
            Offline.Throws<ArgumentException>(() => Check(Pallets, orders, new[] { stock[0], stock[0] }));
            Offline.Throws<ArgumentOutOfRangeException>(() => Check(Pallets, new[] { ("40", -1L) }, stock));
            Offline.Throws<ArgumentOutOfRangeException>(() => Check(Pallets, orders, new[] { ("40", -1L, 0L) }));
            Offline.Throws<ArgumentOutOfRangeException>(() => Check(Pallets, orders, new[] { ("40", 0L, -1L) }));
        }
    }
}

