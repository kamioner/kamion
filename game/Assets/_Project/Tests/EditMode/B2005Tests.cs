using Game.Gameplay;
using NUnit.Framework;
using F = Game.Gameplay.CargoFit.Feature;
using V = Game.Gameplay.ReceiptExpiryMargin.Verdict;

namespace Game.Tests.EditMode
{
    public class B2005Tests
    {
        [TestCase(null, V.Unknown)]
        [TestCase(F.None, V.Incompatible)]
        [TestCase(F.Pallets, V.MeetsMinimum)]
        [TestCase(F.Pallets | F.Refrigeration, V.MeetsMinimum)]
        public void Declaration(F? declared, V expected)
        {
            var result = ReceiptExpiryMargin.Check(declared, "A", "A", 123, 172923, 2);
            Assert.AreEqual(expected, result.Status);
            Assert.AreEqual(expected == V.MeetsMinimum ? (long?)2 : null, result.FullDays);
        }

        [TestCase((F)9, V.Unknown)]
        [TestCase(F.None, V.Incompatible)]
        public void DeclarationTakesPriority(F declared, V expected)
        {
            var result = ReceiptExpiryMargin.Check(declared, "A", "A", -1, null, null);
            Assert.AreEqual(expected, result.Status);
            Assert.IsNull(result.FullDays);
        }

        [TestCase(123L, 123L, 2L, V.Expired, 0L)]
        [TestCase(124L, 123L, 0L, V.Expired, 0L)]
        [TestCase(123L, 172923L, 2L, V.MeetsMinimum, 2L)]
        [TestCase(123L, 172922L, 2L, V.TooShort, 1L)]
        [TestCase(123L, 124L, 0L, V.MeetsMinimum, 0L)]
        [TestCase(123L, 124L, 1L, V.TooShort, 0L)]
        [TestCase(null, 123L, 1L, V.MissingData, null)]
        [TestCase(123L, null, 2L, V.MissingData, null)]
        [TestCase(123L, 124L, null, V.MissingData, null)]
        [TestCase(-1L, long.MaxValue, 1L, V.InvalidData, null)]
        [TestCase(0L, -1L, 0L, V.InvalidData, null)]
        [TestCase(0L, 1L, -1L, V.InvalidData, null)]
        [TestCase(0L, long.MaxValue, long.MaxValue, V.TooShort, 106751991167300L)]
        public void FullDaysAtReceipt(long? receipt, long? expiry, long? minimum, V expected, long? days)
        {
            var result = ReceiptExpiryMargin.Check(F.Pallets, "A", "A", receipt, expiry, minimum);
            Assert.AreEqual(expected, result.Status);
            Assert.AreEqual(days, result.FullDays);
        }

        [TestCase("a")]
        [TestCase(" ")]
        public void RequiresMatchingProduct(string id)
        {
            var result = ReceiptExpiryMargin.Check(F.Pallets, id, "A", 123, 172923, 2);
            Assert.AreEqual(V.MissingData, result.Status);
            Assert.IsNull(result.FullDays);
        }
    }
}
