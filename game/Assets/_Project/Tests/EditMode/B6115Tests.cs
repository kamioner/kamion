using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.FossilTourFees;

namespace Game.Tests.EditMode
{
    public sealed class B6115Tests
    {
        // WORKING_VALUE: synthetic halls, stages and PLN amounts in grosze.
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        static readonly (string, long)[] Rates = { ("A", 700), ("a", 350) };
        static readonly (string, string)[] Stages = { ("x", "A"), ("y", "a"), ("X", "A") };

        static void Check(Settlement result, long total, long due, long refund)
        {
            Assert.AreEqual(total, result.TotalGrosze);
            Assert.AreEqual(due, result.DueGrosze);
            Assert.AreEqual(refund, result.RefundGrosze);
        }

        [Test]
        public void FullTourUsesOneAdvanceAcrossRepeatedHall()
        {
            var outcome = Settle(Pallets | CargoFit.Feature.LooseBulk, Rates, Stages,
                new[] { ("X", true), ("y", true), ("x", true) }, 800);
            Assert.AreEqual(CargoFit.Verdict.Compatible, outcome.Status);
            Check(outcome.Result.Value, 1750, 950, 0);
        }

        [Test]
        public void PartialTourIgnoresDuplicatesAndPreservesInputs()
        {
            var receipts = new[] { ("y", false), ("x", true), ("x", true), ("y", false) };
            var original = receipts.Clone();
            var rates = Rates.Clone();
            var stages = Stages.Clone();
            for (int i = 0; i < 2; i++)
                Check(Settle(Pallets, Rates, Stages, receipts, 900).Result.Value, 700, 0, 200);
            Assert.AreEqual(original, receipts);
            Assert.AreEqual(rates, Rates);
            Assert.AreEqual(stages, Stages);
        }

        [Test]
        public void ExactAdvanceAndNoReceipts()
        {
            Check(Settle(Pallets, Rates, Stages, new[] { ("y", true) }, 350).Result.Value, 350, 0, 0);
            Check(Settle(Pallets, Rates, Stages, Array.Empty<(string, bool)>(), long.MaxValue)
                .Result.Value, 0, 0, long.MaxValue);
        }

        [Test]
        public void CargoGatePrecedesSettlement()
        {
            foreach (CargoFit.Feature? declared in new CargoFit.Feature?[] { null, (CargoFit.Feature)9 })
            {
                var unknown = Settle(declared, null, null, null, -1);
                Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Status);
                Assert.IsNull(unknown.Result);
            }
            var blocked = Settle(CargoFit.Feature.None, Rates, Stages, new[] { ("x", true) }, 0);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, blocked.Status);
            Assert.IsNull(blocked.Result);
        }

        [Test]
        public void RejectsConflictsAndUnknownReceipts()
        {
            Assert.Throws<ArgumentException>(() => Settle(Pallets, Rates, Stages,
                new[] { ("x", true), ("x", false) }, 0));
            foreach (string id in new[] { null, " ", "z" })
                Assert.Throws<ArgumentException>(() => Settle(Pallets, Rates, Stages, new[] { (id, false) }, 0));
        }

        [Test]
        public void RejectsInvalidDefinitionsAndAmounts()
        {
            var none = Array.Empty<(string, bool)>();
            Assert.Throws<ArgumentNullException>(() => Settle(Pallets, null, Stages, none, 0));
            Assert.Throws<ArgumentNullException>(() => Settle(Pallets, Rates, null, none, 0));
            Assert.Throws<ArgumentNullException>(() => Settle(Pallets, Rates, Stages, null, 0));
            Assert.Throws<ArgumentException>(() => Settle(Pallets, new[] { (" ", 0L) }, Stages, none, 0));
            Assert.Throws<ArgumentException>(() => Settle(Pallets, new[] { ("A", 0L), ("A", 0L) }, Stages, none, 0));
            Assert.Throws<ArgumentException>(() => Settle(Pallets, Rates, new[] { ("", "A") }, none, 0));
            Assert.Throws<ArgumentException>(() => Settle(Pallets, Rates, new[] { ("x", "B") }, none, 0));
            Assert.Throws<ArgumentException>(() => Settle(Pallets, Rates, new[] { ("x", "A"), ("x", "a") }, none, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => Settle(Pallets, Rates, Stages, none, -1));
            Assert.Throws<ArgumentOutOfRangeException>(() => Settle(Pallets, new[] { ("A", -1L) }, Stages, none, 0));
        }

        [Test]
        public void OnlyAcceptedStagesCanOverflow()
        {
            var rates = new[] { ("A", long.MaxValue), ("a", 0L) };
            Check(Settle(Pallets, rates, Stages, new[] { ("x", true), ("y", true) }, 0)
                .Result.Value, long.MaxValue, long.MaxValue, 0);
            Assert.Throws<OverflowException>(() => Settle(Pallets, rates, Stages,
                new[] { ("x", true), ("X", true) }, long.MaxValue));
        }
    }
}
