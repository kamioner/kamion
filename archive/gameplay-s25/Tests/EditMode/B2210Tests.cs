using NUnit.Framework;
using Game.Gameplay;
using Feature = Game.Gameplay.CargoFit.Feature;
using S = Game.Gameplay.FerryChange.Status;

namespace Game.Tests.EditMode
{
    public class B2210Tests
    {
        private const Feature P = Feature.Pallets;

        [Test]
        public void QuotesOnlyCompatibleValidChanges()
        {
            // WORKING_VALUE
            Check(P, 10000, 500, 12000, S.Calculated, -1500, 0, 1500);
            Check(P, 10000, 500, 10500, S.Calculated, 0, 0, 0);
            Check(P, 10000, 500, 8000, S.Calculated, 2500, 2500, 0);
            Check(P, 0, 0, 0, S.Calculated, 0, 0, 0);
            Check(null, 10000, 500, 8000, S.Unknown);
            Check(Feature.None, 10000, 500, 8000, S.Incompatible);
            Check(P, null, 0, 0, S.MissingAmount);
            Check(P, 0, null, 0, S.MissingAmount);
            Check(P, 0, 0, null, S.MissingAmount);
            Check(P, -1, 0, 0, S.InvalidAmount);
            Check(P, 0, -1, 0, S.InvalidAmount);
            Check(P, 0, 0, -1, S.InvalidAmount);
            Check(P, long.MaxValue, 1, 0, S.Overflow);
            Check(P, long.MaxValue, 1, 1, S.Calculated, long.MaxValue, long.MaxValue, 0);
            Check(P, 0, 0, long.MaxValue, S.Calculated, -long.MaxValue, 0, long.MaxValue);
        }

        private static void Check(Feature? declared, long? ticket, long? fee, long? credit,
            S state, long? balance = null, long? surcharge = null, long? refund = null)
        {
            var result = FerryChange.Calculate(P, declared, ticket, fee, credit);
            Assert.AreEqual(state, result.State);
            Assert.AreEqual(balance, result.BalanceGr);
            Assert.AreEqual(surcharge, result.SurchargeGr);
            Assert.AreEqual(refund, result.RefundGr);
        }
    }
}
