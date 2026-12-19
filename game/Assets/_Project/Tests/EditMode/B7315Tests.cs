using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.BalloonMeetInvoice;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: all sample rates and deliveries.
    public class B7315Tests
    {
        private const CargoFit.Feature Fit = CargoFit.Feature.Pallets;
        private static readonly Tariff A = new Tariff("A", 125, 70, true);
        private static readonly Receipt P = new Receipt("p", "A", true, true);

        [Test]
        public void MultipleSecondSiteReceiptsChargeOncePerTeam()
        {
            var rates = new[] { new Tariff("a", 30, 10, true), A };
            var events = new[] { P, new Receipt("q", "a", true, true),
                new Receipt("r", "A", true, true), new Receipt("s", "A", true, false) };
            var result = Calculate(Fit | CargoFit.Feature.Refrigeration, rates, events);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Status);
            Assert.AreEqual(2, result.Lines.Count);
            var first = result.Lines[0];
            Assert.AreEqual("A", first.TeamId);
            Assert.AreEqual(3, first.AcceptedPallets);
            Assert.AreEqual(375L, first.BaseGrosze);
            Assert.AreEqual(70L, first.SurchargeGrosze);
            Assert.AreEqual(445L, first.DueGrosze);
            Assert.AreEqual(40L, result.Lines[1].DueGrosze);
            CollectionAssert.AreEqual(result.Lines, Calculate(Fit, rates, events).Lines);
            Assert.AreEqual("a", rates[0].TeamId);
            Assert.AreEqual("q", events[1].PalletId);
        }

        [Test]
        public void OnlyRefusalsAndIdleTeamHaveZeroDue()
        {
            var lines = Calculate(Fit, new[] { A, new Tariff("B", 2, 3, true) },
                new[] { new Receipt("x", "A", false, true), new Receipt("y", "A", false, false) }).Lines;
            Assert.AreEqual(0, lines[0].AcceptedPallets);
            Assert.AreEqual(0L, lines[0].DueGrosze);
            Assert.AreEqual(0L, lines[1].DueGrosze);
        }

        [Test]
        public void RefusalAtSecondSiteDoesNotQualifyFirstSiteDelivery()
        {
            Assert.AreEqual(125L, Calculate(Fit, new[] { A }, new[] {
                new Receipt("x", "A", false, true), new Receipt("y", "A", true, false) }).Lines[0].DueGrosze);
        }

        [Test]
        public void UnconfirmedSitePaysBaseOnly()
        {
            Assert.AreEqual(125L, Calculate(Fit, new[] { new Tariff("A", 125, 70, false) },
                new[] { P }).Lines[0].DueGrosze);
        }

        [Test]
        public void CargoGateReturnsNoLines()
        {
            var unknown = Calculate(null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Status);
            Assert.IsNull(unknown.Lines);
            var bad = Calculate(CargoFit.Feature.None, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, bad.Status);
            Assert.IsNull(bad.Lines);
            Assert.AreEqual(CargoFit.Verdict.Unknown, Calculate((CargoFit.Feature)8, null, null).Status);
        }

        [Test]
        public void RejectsInvalidDefinitionsAndReceipts()
        {
            var rates = new[] { A };
            var events = new[] { P };
            Assert.Throws<ArgumentNullException>(() => Calculate(Fit, null, events));
            Assert.Throws<ArgumentNullException>(() => Calculate(Fit, rates, null));
            Assert.Throws<ArgumentException>(() => Calculate(Fit, new[] { A, A }, events));
            Assert.Throws<ArgumentException>(() => Calculate(Fit, new Tariff[1], events));
            Assert.Throws<ArgumentException>(() => Calculate(Fit, rates, new[] { P, P }));
            Assert.Throws<ArgumentException>(() => Calculate(Fit, rates, new[] { new Receipt(" ", "A", true, true) }));
            Assert.Throws<ArgumentException>(() => Calculate(Fit, rates, new[] { new Receipt("p", "B", false, true) }));
            Assert.Throws<ArgumentOutOfRangeException>(() => Calculate(Fit, new[] { new Tariff("A", -1, 0, true) }, events));
            Assert.Throws<ArgumentOutOfRangeException>(() => Calculate(Fit, new[] { new Tariff("A", 0, -1, false) }, events));
        }

        [Test]
        public void ChecksBothArithmeticBoundaries()
        {
            var max = new[] { new Tariff("A", long.MaxValue, 0, true) };
            Assert.AreEqual(long.MaxValue, Calculate(Fit, max, new[] { P }).Lines[0].DueGrosze);
            Assert.Throws<OverflowException>(() => Calculate(Fit, max, new[] { P, new Receipt("q", "A", true, false) }));
            Assert.Throws<OverflowException>(() => Calculate(Fit,
                new[] { new Tariff("A", long.MaxValue, 1, true) }, new[] { P }));
        }
    }
}
