using System;
using System.Linq;
using Game.Gameplay;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    public class B1202Tests
    {
        // WORKING_VALUE: daily cash changes from an opening balance of 10 PLN.
        private static BalanceDrawdown Measure(params decimal[] changes)
        {
            var events = changes.Select((x, i) => new CashReconciliation.CashEvent(
                Guid.NewGuid(), TimeSpan.FromDays(4 + i), x));
            return BalanceDrawdown.Calculate(CompanyDaySeries.Project(
                4, 10m, events, TimeSpan.FromDays(4 + changes.Length)));
        }

        [Test]
        public void LaterRecoveryDoesNotReplacePreviousPeak()
        {
            var result = Measure(10, -12, 22);
            Assert.AreEqual(12m, result.AmountPln);
            Assert.AreEqual(4, result.PeakDay);
            Assert.IsFalse(result.PeakIsOpening);
            Assert.AreEqual(5, result.TroughDay);
        }

        [Test]
        public void EqualFallsKeepFirstOpeningAndFirstNegativeClose()
        {
            var result = Measure(-12.25m, 12.25m, -12.25m);
            Assert.AreEqual(12.25m, result.AmountPln);
            Assert.AreEqual(4, result.PeakDay);
            Assert.IsTrue(result.PeakIsOpening);
            Assert.AreEqual(4, result.TroughDay);
        }

        [Test]
        public void NoDeclineHasNoDates()
        {
            foreach (var result in new[] { Measure(), Measure(0), Measure(1, 2) })
            {
                Assert.AreEqual(0m, result.AmountPln);
                Assert.IsNull(result.PeakDay);
                Assert.IsNull(result.TroughDay);
                Assert.IsFalse(result.PeakIsOpening);
            }
        }
    }
}
