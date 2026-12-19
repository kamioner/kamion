using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.OrchardRowBundles;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic contract examples.
    public class B8102Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        private static void CheckRows(int capacity, int[] queue, int full, int missing, params int[] tail)
        {
            var result = Fill(Pallets, capacity, queue);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Status);
            Assert.AreEqual(full, result.Rows.FullRows);
            Assert.AreEqual(missing, result.Rows.Missing);
            CollectionAssert.AreEqual(tail, result.Rows.Remaining);
        }

        [Test]
        public void ExactFinish()
        {
            CheckRows(5, new[] { 2, 3, 5 }, 2, 0);
        }

        [Test]
        public void OversizedFirst()
        {
            CheckRows(5, new[] { 6, 5 }, 0, 5, 6, 5);
        }

        [Test]
        public void BlockedAfterFullRow()
        {
            CheckRows(5, new[] { 5, 6 }, 1, 5, 6);
        }

        [Test]
        public void StockEndsMidRow()
        {
            CheckRows(5, new[] { 5, 2, 2 }, 1, 1);
        }

        [Test]
        public void EmptyStock()
        {
            CheckRows(5, Array.Empty<int>(), 0, 0);
        }

        [Test]
        public void NoSkippingOrMutation()
        {
            int[] queue = { 3, 2, 4, 2, 1 };
            CheckRows(5, queue, 1, 1, 2, 1);
            CheckRows(5, queue, 1, 1, 2, 1);
            CollectionAssert.AreEqual(new[] { 3, 2, 4, 2, 1 }, queue);
            var snapshot = Fill(Pallets | CargoFit.Feature.Refrigeration, 5, queue);
            queue[3] = 9;
            CollectionAssert.AreEqual(new[] { 2, 1 }, snapshot.Rows.Remaining);
        }

        [Test]
        public void AvoidsOverflow()
        {
            const int max = int.MaxValue;
            CheckRows(max, new[] { max, max, max - 1, max }, 2, 1, max);
        }

        [Test]
        public void RejectsBadDataEvenBehindBlock()
        {
            Assert.Throws<ArgumentNullException>(() => Fill(Pallets, 1, null));
            Assert.Throws<ArgumentOutOfRangeException>(() => Fill(Pallets, 0, new[] { 1 }));
            Assert.Throws<ArgumentOutOfRangeException>(() => Fill(Pallets, -1, new[] { 1 }));
            Assert.Throws<ArgumentOutOfRangeException>(() => Fill(Pallets, 1, new[] { 0 }));
            Assert.Throws<ArgumentOutOfRangeException>(() => Fill(Pallets, 1, new[] { 2, -1 }));
        }

        [Test]
        public void CargoFitPrecedesValidation()
        {
            var unknown = Fill(null, 0, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Status);
            Assert.IsNull(unknown.Rows);
            var invalid = Fill((CargoFit.Feature)9, 0, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, invalid.Status);
            Assert.IsNull(invalid.Rows);
            var incompatible = Fill(CargoFit.Feature.None, 0, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatible.Status);
            Assert.IsNull(incompatible.Rows);
        }
    }
}
