using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.PaneRescueDeposit;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: sample tariffs in grosze.
    public class B7914Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void TariffChangeOnlyAffectsLaterIssues()
        {
            long tariff = 1250;
            var first = new Issue("Z", tariff);
            tariff = 2100;
            var issues = new[] { first, new Issue("A", tariff) };
            var before = Settle(Pallets, issues, Array.Empty<string>()).Result;
            Assert.AreEqual(3350L, before.RetainedGr);
            Assert.AreEqual(0L, before.RefundedGr);

            var after = Settle(Pallets | CargoFit.Feature.Refrigeration, issues, new[] { "Z" });
            Assert.AreEqual(CargoFit.Verdict.Compatible, after.Verdict);
            Assert.AreEqual(1250L, after.Result.Returns[0].RefundGr);
            Assert.AreEqual(1250L, after.Result.RefundedGr);
            Assert.AreEqual(2100L, after.Result.RetainedGr);
        }

        [Test]
        public void AnomaliesKeepTheirPositionsAndNeverPay()
        {
            var issues = new[] { new Issue("A", 10), new Issue("Z", 20) };
            var events = new[] { "Z", "a", "Z", "A" };
            var result = Settle(Pallets, issues, events).Result;
            Assert.AreEqual(4, result.Returns.Count);
            Assert.AreEqual(Outcome.Refunded, result.Returns[0].Status);
            Assert.AreEqual("a", result.Returns[1].RackId);
            Assert.AreEqual(Outcome.Foreign, result.Returns[1].Status);
            Assert.AreEqual(0L, result.Returns[1].RefundGr);
            Assert.AreEqual(Outcome.Duplicate, result.Returns[2].Status);
            Assert.AreEqual(0L, result.Returns[2].RefundGr);
            Assert.AreEqual(10L, result.Returns[3].RefundGr);
            Assert.AreEqual(30L, result.RefundedGr);
            Assert.AreEqual(0L, result.RetainedGr);
        }

        [Test]
        public void CargoGatePrecedesInputValidation()
        {
            var missing = Settle(null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, missing.Verdict);
            Assert.IsNull(missing.Result);
            var unknown = Settle((CargoFit.Feature)8, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Verdict);
            Assert.IsNull(unknown.Result);
            var blocked = Settle(CargoFit.Feature.None, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, blocked.Verdict);
            Assert.IsNull(blocked.Result);
        }

        [Test]
        public void RejectsMalformedListsAndIds()
        {
            var empty = Array.Empty<string>();
            var issues = Array.Empty<Issue>();
            Assert.Throws<ArgumentNullException>(() => Settle(Pallets, null, empty));
            Assert.Throws<ArgumentNullException>(() => Settle(Pallets, issues, null));
            Assert.Throws<ArgumentException>(() => Settle(Pallets, new Issue[1], empty));
            Assert.Throws<ArgumentException>(() => Settle(Pallets, new[] { new Issue(" ", 1) }, empty));
            Assert.Throws<ArgumentException>(() => Settle(Pallets, issues, new string[] { null }));
            Assert.Throws<ArgumentException>(() => Settle(Pallets, issues, new[] { "" }));
            Assert.Throws<ArgumentException>(() => Settle(Pallets, issues, new[] { "A " }));
        }

        [Test]
        public void RejectsDuplicateDefinitionsNegativeAmountsAndOverflow()
        {
            var empty = Array.Empty<string>();
            var one = new Issue("A", 1);
            Assert.Throws<ArgumentException>(() => Settle(Pallets, new[] { one, one }, empty));
            Assert.Throws<ArgumentOutOfRangeException>(() => Settle(Pallets, new[] { new Issue("A", -1) }, empty));
            Assert.Throws<OverflowException>(() => Settle(Pallets, new[] { one, new Issue("B", long.MaxValue) }, empty));
        }

        [Test]
        public void ZeroAndMaximumDepositsUseSeparateOrdinalIds()
        {
            var issues = new[] { new Issue("A", 0), new Issue("a", long.MaxValue) };
            var result = Settle(Pallets, issues, new[] { "A", "A", "a" }).Result;
            Assert.AreEqual(Outcome.Refunded, result.Returns[0].Status);
            Assert.AreEqual(Outcome.Duplicate, result.Returns[1].Status);
            Assert.AreEqual(long.MaxValue, result.RefundedGr);
            Assert.AreEqual(0L, result.RetainedGr);
        }

        [Test]
        public void ReplayLeavesInputsUnchanged()
        {
            var issues = new[] { new Issue("Z", 3), new Issue("A", 5) };
            var events = new[] { "Z", "A" };
            var first = Settle(Pallets, issues, events).Result;
            var second = Settle(Pallets, issues, events).Result;
            Assert.AreEqual("Z", issues[0].RackId);
            Assert.AreEqual(3L, issues[0].ChargedGr);
            Assert.AreEqual("Z", events[0]);
            Assert.AreEqual("A", events[1]);
            Assert.AreEqual(first.Returns[0], second.Returns[0]);
            Assert.AreEqual(first.Returns[1], second.Returns[1]);
            Assert.AreEqual(first.RefundedGr, second.RefundedGr);
            Assert.AreEqual(first.RetainedGr, second.RetainedGr);
        }
    }
}
