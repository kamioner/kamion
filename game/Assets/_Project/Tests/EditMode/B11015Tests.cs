using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.PuppetMidnightLedger;

namespace Game.Tests.EditMode
{
    public class B11015Tests
    {
        // WORKING_VALUE: fictional festival history and settings.
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        readonly Settings settings = new Settings
        {
            ProfileId = "profil", CompanyId = "scena", FuelGroszPerLitre = 610
        };
        readonly Trip[] trips =
        {
            new Trip("b", "teatr", 0, 2, true),
            new Trip("a", "teatr", 20, 1, true),
            new Trip("c", "teatr", 1439, 0, true),
            new Trip("d", "teatr", 1440, 1, false)
        };
        readonly Payment[] payments =
        {
            new Payment("b", 1439, 2000), new Payment("a", 1439, 3000),
            new Payment("c", 1440, 4000)
        };

        [Test]
        public void FirstDay()
        {
            var result = CloseDay(Pallets, settings, 1440, trips, payments);
            Assert.AreEqual(Status.Closed, result.State);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
            var day = result.Day;
            Assert.AreEqual("PLN", day.Currency);
            Assert.AreEqual("profil", day.ProfileId);
            Assert.AreEqual("scena", day.CompanyId);
            Assert.AreEqual(0L, day.FromMinute);
            Assert.AreEqual(1440L, day.UntilMinute);
            Assert.AreEqual(3, day.Trips.Count);
            Assert.AreEqual(2, day.Payments.Count);
            Assert.AreEqual("b", day.Payments[0].TripId);
            Assert.AreEqual("a", day.Payments[1].TripId);
            Assert.AreEqual(5000L, day.IncomeGrosz);
            Assert.AreEqual(1830L, day.FuelGrosz);
            Assert.AreEqual(3170L, day.NetGrosz);
            Assert.IsEmpty(day.RegularClientIds);
        }

        [Test]
        public void MidnightPaymentUnlocksOffersNextDay()
        {
            var day = CloseDay(Pallets, settings, 2880, trips, payments).Day;
            Assert.AreEqual(1440L, day.FromMinute);
            Assert.AreEqual(1, day.Trips.Count);
            Assert.AreEqual("d", day.Trips[0].Id);
            Assert.AreEqual(1, day.Payments.Count);
            Assert.AreEqual("c", day.Payments[0].TripId);
            Assert.AreEqual(4000L, day.IncomeGrosz);
            Assert.AreEqual(3390L, day.NetGrosz);
            CollectionAssert.AreEqual(new[] { "teatr" }, day.RegularClientIds);
        }

        [Test]
        public void FailedDeliveryDoesNotQualify()
        {
            var paid = new[] { payments[0], payments[1], new Payment("d", 1440, 100) };
            var day = CloseDay(Pallets, settings, 2880, trips, paid).Day;
            Assert.IsEmpty(day.RegularClientIds);
            Assert.AreEqual(-510L, day.NetGrosz);
        }

        [Test]
        public void CargoGateAndEarlyClose()
        {
            var unknown = CloseDay(null, null, 0, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Fit);
            Assert.IsNull(unknown.Day);
            var blocked = CloseDay(CargoFit.Feature.None, settings, 1440, trips, payments);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, blocked.Fit);
            Assert.AreEqual(Status.CargoBlocked, blocked.State);
            Assert.IsNull(blocked.Day);
            var early = CloseDay(Pallets, settings, 1439, trips, payments);
            Assert.AreEqual(Status.NotMidnight, early.State);
            Assert.IsNull(early.Day);
        }

        void Invalid(Trip[] history, params Payment[] receipts)
        {
            var result = CloseDay(Pallets, settings, 1440, history, receipts);
            Assert.AreEqual(Status.InvalidData, result.State);
            Assert.IsNull(result.Day);
        }

        [Test]
        public void InvalidHistory()
        {
            Invalid(new[] { trips[0], trips[0] });
            Invalid(new[] { new Trip(" ", "x", 0, 0, true) });
            Invalid(new[] { trips[1], trips[0] });
            Invalid(trips, new Payment("B", 1, 1));
            Invalid(trips, payments[0], payments[0]);
            Invalid(trips, new Payment("a", 19, 1));
            Invalid(trips, new Payment("b", 0, -1));
            Invalid(trips, payments[2], payments[0]);
        }

        [Test]
        public void OverflowIsAtomic()
        {
            Invalid(trips, new Payment("b", 0, long.MaxValue), payments[1]);
            Invalid(new[] { new Trip("x", "y", 1, long.MaxValue, true) });
        }

        [Test]
        public void ReplayPreservesInput()
        {
            var original = (Payment[])payments.Clone();
            var history = (Trip[])trips.Clone();
            var first = CloseDay(Pallets, settings, 1440, trips, payments).Day;
            var again = CloseDay(Pallets, settings, 1440, trips, payments).Day;
            CollectionAssert.AreEqual(original, payments);
            CollectionAssert.AreEqual(history, trips);
            CollectionAssert.AreEqual(first.Payments, again.Payments);
            CollectionAssert.AreEqual(first.Trips, again.Trips);
            Assert.AreEqual(first.NetGrosz, again.NetGrosz);
        }
    }
}
