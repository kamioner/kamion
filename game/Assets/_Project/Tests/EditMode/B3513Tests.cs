using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.QuarryCertificateScope;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic batch numbers and simulation minutes.
    public class B3513Tests
    {
        const CargoFit.Feature Bulk = CargoFit.Feature.LooseBulk;

        static Certificate Cert(long first, long last, string id = "A", string fraction = "F",
            long from = 10, long until = 20)
            => new Certificate(id, fraction, first, last, from, until);

        static void Verify(Coverage expected, long? missing, params Certificate[] certificates)
        {
            var result = Check(Bulk, "F", 1, 6, 10, certificates);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
            Assert.AreEqual(expected, result.Status);
            Assert.AreEqual(missing, result.FirstMissing);
        }

        [Test]
        public void AdjacentAtOpeningMinutePreserveOrder()
        {
            var input = new[] { Cert(4, 6, "B"), Cert(1, 3) };
            Verify(Coverage.Complete, null, input);
            Assert.AreEqual("B", input[0].Id);
            Assert.AreEqual("A", input[1].Id);
        }

        [Test]
        public void NestedAndOverlappingRangesLeaveFirstGap()
        {
            Verify(Coverage.Gap, 5, Cert(0, 3), Cert(0, 1, "B"), Cert(3, 4, "C"), Cert(6, 9, "D"));
        }

        [Test]
        public void ExpiredFutureAndDifferentFractionCannotFillGap()
        {
            Verify(Coverage.Gap, 3, Cert(1, 2), Cert(3, 6, "B", "f"),
                Cert(3, 6, "C", from: 0, until: 10), Cert(3, 6, "D", from: 11));
        }

        [Test]
        public void EmptyListLeavesFirstBatchMissing()
        {
            Verify(Coverage.Gap, 1);
        }

        [Test]
        public void LastBatchIsRequired()
        {
            Verify(Coverage.Gap, 6, Cert(1, 5));
        }

        [Test]
        public void MaximumBatchCanBeCovered()
        {
            const long max = long.MaxValue;
            var result = Check(Bulk, "F", max - 1, max, 10,
                new[] { Cert(max - 1, max - 1), Cert(max, max, "B") });
            Assert.AreEqual(Coverage.Complete, result.Status);
            Assert.AreEqual(null, result.FirstMissing);
        }

        [Test]
        public void InvalidRequest()
        {
            var input = new[] { Cert(1, 6) };
            Assert.AreEqual(Coverage.InvalidInput, Check(Bulk, " ", 1, 6, 10, input).Status);
            Assert.AreEqual(Coverage.InvalidInput, Check(Bulk, "F", 6, 1, 10, input).Status);
            Assert.AreEqual(Coverage.InvalidInput, Check(Bulk, "F", -1, 6, 10, input).Status);
            Assert.AreEqual(Coverage.InvalidInput, Check(Bulk, "F", 1, 6, -1, input).Status);
            Assert.AreEqual(Coverage.InvalidInput, Check(Bulk, "F", 1, 6, 10, null).Status);
        }

        [Test]
        public void InvalidCertificateEvenAfterFullCoverage()
        {
            Verify(Coverage.InvalidInput, null, Cert(1, 6), Cert(2, 1, "B"));
            Verify(Coverage.InvalidInput, null, Cert(1, 6, " "));
            Verify(Coverage.InvalidInput, null, Cert(1, 6, fraction: null));
            Verify(Coverage.InvalidInput, null, Cert(-1, 6));
            Verify(Coverage.InvalidInput, null, Cert(1, 6, from: -1));
            Verify(Coverage.InvalidInput, null, Cert(1, 6, until: 10));
        }

        [Test]
        public void UnknownSkipsValidation()
        {
            var result = Check(null, null, 6, 1, -1, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, result.Fit);
            Assert.AreEqual(Coverage.NotChecked, result.Status);
            Assert.AreEqual(null, result.FirstMissing);
        }

        [Test]
        public void IncompatibleSkipsValidation()
        {
            var result = Check(CargoFit.Feature.Pallets, null, 6, 1, -1, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, result.Fit);
            Assert.AreEqual(Coverage.NotChecked, result.Status);
            Assert.AreEqual(null, result.FirstMissing);
        }
    }
}
