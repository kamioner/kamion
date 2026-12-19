using System;
using System.Collections.Generic;
using Game.Gameplay;
using NUnit.Framework;
using Feature = Game.Gameplay.CargoFit.Feature;
using Lot = Game.Gameplay.DairyHaulShelf.Lot;
using LotStatus = Game.Gameplay.DairyHaulShelf.LotStatus;
using Outcome = Game.Gameplay.DairyHaulShelf.Outcome;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: fictional dairy pallet lot IDs and simulation minutes.
    public class B8711Tests
    {
        private const Feature Reefer = Feature.Pallets | Feature.Refrigeration;

        [Test]
        public void TypicalMixedDeliverySplitsAndSortsByOrdinalId()
        {
            var lots = new[]
            {
                new Lot("lot-a", 1500),
                new Lot("LOT-B", 1600),
                new Lot("LOT-C", 650),
                new Lot("LOT-D", 500),
                new Lot("LOT-E", 600),
                new Lot("LOT-F", 719)
            };

            var res = DairyHaulShelf.Evaluate(Reefer, unloadEndMinute: 600, minimumRemainingMinutes: 120, lots);

            Assert.AreEqual(Outcome.Partial, res.Status);
            Assert.IsNotNull(res.Result);
            Assert.AreEqual(600, res.Result.UnloadEndMinute);
            Assert.AreEqual(120, res.Result.MinimumRemainingMinutes);

            Assert.AreEqual(2, res.Result.Accepted.Count);
            AssertEval(res.Result.Accepted[0], "LOT-B", 1600, 1000, LotStatus.Accepted);
            AssertEval(res.Result.Accepted[1], "lot-a", 1500, 900, LotStatus.Accepted);

            Assert.AreEqual(2, res.Result.Expired.Count);
            AssertEval(res.Result.Expired[0], "LOT-D", 500, -100, LotStatus.Expired);
            AssertEval(res.Result.Expired[1], "LOT-E", 600, 0, LotStatus.Expired);

            Assert.AreEqual(2, res.Result.TooShort.Count);
            AssertEval(res.Result.TooShort[0], "LOT-C", 650, 50, LotStatus.TooShort);
            AssertEval(res.Result.TooShort[1], "LOT-F", 719, 119, LotStatus.TooShort);
        }

        [Test]
        public void BoundaryPositiveRemainingEqualToMinimumAccepted()
        {
            var lots = new[]
            {
                new Lot("EXACT", 720),
                new Lot("ONE-SHORT", 719),
                new Lot("AT-END", 600),
                new Lot("PAST", 599)
            };

            var res = DairyHaulShelf.Evaluate(Reefer, 600, 120, lots);

            Assert.AreEqual(Outcome.Partial, res.Status);
            Assert.AreEqual(1, res.Result.Accepted.Count);
            AssertEval(res.Result.Accepted[0], "EXACT", 720, 120, LotStatus.Accepted);

            Assert.AreEqual(1, res.Result.TooShort.Count);
            AssertEval(res.Result.TooShort[0], "ONE-SHORT", 719, 119, LotStatus.TooShort);

            Assert.AreEqual(2, res.Result.Expired.Count);
            AssertEval(res.Result.Expired[0], "AT-END", 600, 0, LotStatus.Expired);
            AssertEval(res.Result.Expired[1], "PAST", 599, -1, LotStatus.Expired);
        }

        [Test]
        public void ZeroMinimumStillExpiresAtBoundaryAndAcceptsPositive()
        {
            var lots = new[]
            {
                new Lot("ZERO", 100),
                new Lot("ONE", 101)
            };

            var res = DairyHaulShelf.Evaluate(Reefer, 100, 0, lots);

            Assert.AreEqual(Outcome.Partial, res.Status);
            Assert.AreEqual(1, res.Result.Accepted.Count);
            AssertEval(res.Result.Accepted[0], "ONE", 101, 1, LotStatus.Accepted);
            Assert.AreEqual(1, res.Result.Expired.Count);
            AssertEval(res.Result.Expired[0], "ZERO", 100, 0, LotStatus.Expired);
            Assert.AreEqual(0, res.Result.TooShort.Count);
        }

        [Test]
        public void AllAcceptedAndAllRejectedOutcomes()
        {
            var allGood = DairyHaulShelf.Evaluate(Reefer, 100, 60, new[] { new Lot("A", 160), new Lot("B", 200) });
            Assert.AreEqual(Outcome.AllAccepted, allGood.Status);
            Assert.AreEqual(2, allGood.Result.Accepted.Count);
            Assert.AreEqual(0, allGood.Result.Expired.Count);
            Assert.AreEqual(0, allGood.Result.TooShort.Count);

            var allTooShort = DairyHaulShelf.Evaluate(Reefer, 100, 60, new[] { new Lot("A", 120), new Lot("B", 159) });
            Assert.AreEqual(Outcome.AllRejected, allTooShort.Status);
            Assert.AreEqual(0, allTooShort.Result.Accepted.Count);
            Assert.AreEqual(0, allTooShort.Result.Expired.Count);
            Assert.AreEqual(2, allTooShort.Result.TooShort.Count);

            var allExpired = DairyHaulShelf.Evaluate(Reefer, 100, 60, new[] { new Lot("A", 100), new Lot("B", 50) });
            Assert.AreEqual(Outcome.AllRejected, allExpired.Status);
            Assert.AreEqual(0, allExpired.Result.Accepted.Count);
            Assert.AreEqual(2, allExpired.Result.Expired.Count);
            Assert.AreEqual(0, allExpired.Result.TooShort.Count);
        }

        [Test]
        public void ExtremeLongValuesWithoutOverflow()
        {
            var maxFit = DairyHaulShelf.Evaluate(Reefer, 0, long.MaxValue, new[] { new Lot("M", long.MaxValue) });
            Assert.AreEqual(Outcome.AllAccepted, maxFit.Status);
            AssertEval(maxFit.Result.Accepted[0], "M", long.MaxValue, long.MaxValue, LotStatus.Accepted);

            var hugeMin = DairyHaulShelf.Evaluate(Reefer, long.MaxValue - 10, long.MaxValue,
                new[] { new Lot("S", long.MaxValue) });
            Assert.AreEqual(Outcome.AllRejected, hugeMin.Status);
            AssertEval(hugeMin.Result.TooShort[0], "S", long.MaxValue, 10, LotStatus.TooShort);

            var atMax = DairyHaulShelf.Evaluate(Reefer, long.MaxValue, 0, new[] { new Lot("E", long.MaxValue) });
            Assert.AreEqual(Outcome.AllRejected, atMax.Status);
            AssertEval(atMax.Result.Expired[0], "E", long.MaxValue, 0, LotStatus.Expired);

            var minDiff = DairyHaulShelf.Evaluate(Reefer, long.MaxValue, 1, new[] { new Lot("P", 0) });
            Assert.AreEqual(Outcome.AllRejected, minDiff.Status);
            AssertEval(minDiff.Result.Expired[0], "P", 0, -long.MaxValue, LotStatus.Expired);
        }

        [Test]
        public void CargoFitVerdictsTakePrecedenceOverValidation()
        {
            var unknownNull = DairyHaulShelf.Evaluate(null, -1, -1, null);
            Assert.AreEqual(Outcome.Unknown, unknownNull.Status);
            Assert.IsNull(unknownNull.Result);

            var unknownFlag = DairyHaulShelf.Evaluate((Feature)99, -1, -1, null);
            Assert.AreEqual(Outcome.Unknown, unknownFlag.Status);
            Assert.IsNull(unknownFlag.Result);

            var noReefer = DairyHaulShelf.Evaluate(Feature.Pallets, -1, -1, null);
            Assert.AreEqual(Outcome.Incompatible, noReefer.Status);
            Assert.IsNull(noReefer.Result);

            var noPallets = DairyHaulShelf.Evaluate(Feature.Refrigeration, -1, -1, null);
            Assert.AreEqual(Outcome.Incompatible, noPallets.Status);
            Assert.IsNull(noPallets.Result);

            var none = DairyHaulShelf.Evaluate(Feature.None, -1, -1, null);
            Assert.AreEqual(Outcome.Incompatible, none.Status);
            Assert.IsNull(none.Result);

            var superset = DairyHaulShelf.Evaluate(Reefer | Feature.LooseBulk, 100, 60,
                new[] { new Lot("OK", 200) });
            Assert.AreEqual(Outcome.AllAccepted, superset.Status);
            Assert.IsNotNull(superset.Result);
            Assert.AreEqual(1, superset.Result.Accepted.Count);
        }

        [Test]
        public void InvalidInputCases()
        {
            var valid = new[] { new Lot("L1", 200) };

            AssertInvalid(DairyHaulShelf.Evaluate(Reefer, -1, 10, valid));
            AssertInvalid(DairyHaulShelf.Evaluate(Reefer, 10, -1, valid));
            AssertInvalid(DairyHaulShelf.Evaluate(Reefer, 10, 10, null));
            AssertInvalid(DairyHaulShelf.Evaluate(Reefer, 10, 10, Array.Empty<Lot>()));
            AssertInvalid(DairyHaulShelf.Evaluate(Reefer, 10, 10, new[] { new Lot(null, 200) }));
            AssertInvalid(DairyHaulShelf.Evaluate(Reefer, 10, 10, new[] { new Lot("", 200) }));
            AssertInvalid(DairyHaulShelf.Evaluate(Reefer, 10, 10, new[] { new Lot("   ", 200) }));
            AssertInvalid(DairyHaulShelf.Evaluate(Reefer, 10, 10, new[] { new Lot(" L1", 200) }));
            AssertInvalid(DairyHaulShelf.Evaluate(Reefer, 10, 10, new[] { new Lot("L1 ", 200) }));
            AssertInvalid(DairyHaulShelf.Evaluate(Reefer, 10, 10, new[] { new Lot("L1", -1) }));
            AssertInvalid(DairyHaulShelf.Evaluate(Reefer, 10, 10,
                new[] { new Lot("L1", 200), new Lot("L1", 300) }));

            var caseDistinct = DairyHaulShelf.Evaluate(Reefer, 10, 10,
                new[] { new Lot("lot-1", 200), new Lot("LOT-1", 300) });
            Assert.AreEqual(Outcome.AllAccepted, caseDistinct.Status);
            Assert.AreEqual("LOT-1", caseDistinct.Result.Accepted[0].Id);
            Assert.AreEqual("lot-1", caseDistinct.Result.Accepted[1].Id);
        }

        [Test]
        public void RepeatableAndInputOrderIndependentWithoutMutation()
        {
            var lots = new List<Lot>
            {
                new Lot("C", 900),
                new Lot("A", 500),
                new Lot("B", 650),
                new Lot("D", 600)
            };
            var reversed = new List<Lot>(lots);
            reversed.Reverse();

            var first = DairyHaulShelf.Evaluate(Reefer, 600, 120, lots);
            var second = DairyHaulShelf.Evaluate(Reefer, 600, 120, lots);
            var third = DairyHaulShelf.Evaluate(Reefer, 600, 120, reversed);

            Assert.AreEqual("C", lots[0].Id);
            Assert.AreEqual("A", lots[1].Id);
            Assert.AreEqual("B", lots[2].Id);
            Assert.AreEqual("D", lots[3].Id);

            AssertSameReport(first, second);
            AssertSameReport(first, third);
        }

        private static void AssertInvalid((Outcome Status, DairyHaulShelf.Report Result) res)
        {
            Assert.AreEqual(Outcome.InvalidInput, res.Status);
            Assert.IsNull(res.Result);
        }

        private static void AssertEval(
            DairyHaulShelf.Evaluation actual,
            string id,
            long expiry,
            long remaining,
            LotStatus status)
        {
            Assert.AreEqual(id, actual.Id);
            Assert.AreEqual(expiry, actual.ExpiryMinute);
            Assert.AreEqual(remaining, actual.RemainingMinutes);
            Assert.AreEqual(status, actual.Status);
        }

        private static void AssertSameReport(
            (Outcome Status, DairyHaulShelf.Report Result) expected,
            (Outcome Status, DairyHaulShelf.Report Result) actual)
        {
            Assert.AreEqual(expected.Status, actual.Status);
            Assert.AreEqual(expected.Result.UnloadEndMinute, actual.Result.UnloadEndMinute);
            Assert.AreEqual(expected.Result.MinimumRemainingMinutes, actual.Result.MinimumRemainingMinutes);
            CollectionAssert.AreEqual(expected.Result.Accepted, actual.Result.Accepted);
            CollectionAssert.AreEqual(expected.Result.Expired, actual.Result.Expired);
            CollectionAssert.AreEqual(expected.Result.TooShort, actual.Result.TooShort);
        }
    }
}
