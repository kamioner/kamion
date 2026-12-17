using System;
using NUnit.Framework;
using static Game.Gameplay.CargoFit;
using static Game.Gameplay.ReceiptDefectUnion;

namespace Game.Tests.EditMode
{
    public class B2006Tests
    {
        static (string, string)[] Reports() =>
            new[] { ("A", "mokry"), ("A", "zgnieciony"), ("A", "mokry") };

        [Test]
        public void TwoCausesAndDuplicateAffectOneCarton()
        {
            var rows = Reports();
            var (status, data) = Calculate(Feature.Pallets, rows);
            Assert.AreEqual(Verdict.Compatible, status);
            Assert.AreEqual(1, data.AffectedCount);
            CollectionAssert.AreEqual(new[] { "mokry", "zgnieciony" }, data.CausesByCarton["A"]);
            Assert.AreEqual(2, data.CountsByCause.Count);
            Assert.AreEqual(1, data.CountsByCause["mokry"]);
            Assert.AreEqual(1, data.CountsByCause["zgnieciony"]);
            CollectionAssert.AreEqual(Reports(), rows);
        }

        [TestCase(null, Verdict.Unknown)]
        [TestCase(Feature.None, Verdict.Incompatible)]
        [TestCase((Feature)9, Verdict.Unknown)]
        public void ChecksDeclarationBeforeReadingReports(Feature? declared, Verdict expected)
        {
            var result = Calculate(declared, Reports());
            Assert.AreEqual(expected, result.Status);
            Assert.IsNull(result.Data);
            Assert.IsNull(Calculate(declared, null).Data);
        }

        [Test]
        public void OrdersOrdinallyAndCountsSharedCausePerCarton()
        {
            var data = Calculate(Feature.Pallets, new[] { ("a", "x"), ("A", "x"), ("a", "X") }).Data;
            CollectionAssert.AreEqual(new[] { "A", "a" }, data.CausesByCarton.Keys);
            CollectionAssert.AreEqual(new[] { "X", "x" }, data.CausesByCarton["a"]);
            CollectionAssert.AreEqual(new[] { "X", "x" }, data.CountsByCause.Keys);
            Assert.AreEqual(2, data.CountsByCause["x"]);
            Assert.AreEqual(1, data.CountsByCause["X"]);
        }

        [Test]
        public void DistinguishesEmptyFromMissingReports()
        {
            Assert.AreEqual(0, Calculate(Feature.Pallets, Array.Empty<(string, string)>()).Data.AffectedCount);
            Assert.Throws<ArgumentNullException>(() => Calculate(Feature.Pallets, null));
        }

        [TestCase(null, "x")]
        [TestCase(" ", "x")]
        [TestCase("A", "")]
        [TestCase("A", null)]
        public void RejectsIncompleteReports(string id, string cause)
        {
            Assert.Throws<ArgumentException>(() => Calculate(Feature.Pallets, new[] { (id, cause) }));
        }
    }
}
