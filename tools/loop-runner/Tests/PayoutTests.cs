using System;
using System.IO;
using System.Linq;
using Game.Gameplay;
using Game.UI.Skins;
using Xunit;

namespace LoopRunner.Tests
{
    public sealed class PayoutTests : IDisposable
    {
        readonly string root = Path.Combine(Path.GetTempPath(), "kamion-payout-" + Guid.NewGuid().ToString("N"));
        readonly EconomySettings settings;

        public PayoutTests()
        {
            Directory.CreateDirectory(root);
            string file = Path.Combine(root, "EconomySettings.json");
            File.Copy(Path.Combine(Repo(), "game/Assets/_Project/Gameplay/Resources/EconomySettings.json"), file);
            settings = EconomySettings.Load(file);
        }

        public void Dispose() => Directory.Delete(root, true);

        static string Repo()
        {
            var dir = new DirectoryInfo(AppContext.BaseDirectory);
            while (!Directory.Exists(Path.Combine(dir.FullName, "game", "Assets"))) dir = dir.Parent;
            return dir.FullName;
        }

        static CourseMeter Drive(Guid id, double litres, double seconds = 1080)
        {
            var meter = new CourseMeter();
            meter.Begin(id, true, 50, 7);
            meter.Tick(seconds, 60.1, 7 + litres);
            return meter;
        }

        [Fact]
        public void MeterCountsOnlyThisCourseAndSurvivesACounterReset()
        {
            var meter = new CourseMeter();
            meter.Tick(5, 100, 100);
            Assert.Equal(0, meter.Seconds);
            meter.Begin(Guid.NewGuid(), true, 100, 30);
            meter.Tick(60, 101, 30.4);
            meter.Tick(60, 0, 0);
            meter.Tick(-1, 2, 0.5);
            Assert.Equal(120, meter.Seconds);
            Assert.Equal(3, meter.Km, 6);
            Assert.Equal(0.9, meter.Litres, 6);
        }

        [Fact]
        public void FuelIsBoughtOnceAndTheAmountsAddUpAfterReopening()
        {
            var store = new CompanyProfile.Store(root, settings);
            var company = store.Create("Test");
            var id = store.Accept("etap2-powrot", 0).DeliveryId;
            Assert.Equal(DeliveryLedger.Result.Paid, company.Ledger.ConfirmUnload(id, 246m));

            double tank = 367.8;
            var meter = Drive(id, 4.23);
            var receipt = CourseFuel.Refill(company.Fuel, meter, 600, ref tank);
            Assert.Equal(4.2m, receipt.Litres);
            Assert.Equal(27.30m, receipt.Cost);
            Assert.Equal(372, tank, 6);
            Assert.Equal(1080, receipt.SimulationSeconds);
            CourseFuel.Refill(company.Fuel, meter, 600, ref tank);
            Assert.Equal(372, tank, 6);

            var again = new CompanyProfile.Store(root, settings).Active;
            Assert.Equal(218.70m, again.Balance);
            Assert.Single(again.Fuel.Read().Costs);

            var second = store.Accept("etap2-tam", 0).DeliveryId;
            Assert.Equal(1680, CourseFuel.Refill(again.Fuel, Drive(second, 1, 600), 600, ref tank).SimulationSeconds);
        }

        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void FailedRefillIsReportedAndCanBeRetriedOnce(bool priceMissing)
        {
            var company = new CompanyProfile.Store(root, settings).Create("Test");
            var id = company.Ledger.Accept("etap2-powrot", 0);
            company.Ledger.ConfirmUnload(id, 246m);
            double tank = 367.8;
            var meter = Drive(id, 4.2);
            string price = Path.Combine(root, "EconomySettings.json");
            var bytes = File.ReadAllBytes(price);
            if (priceMissing) File.Delete(price);
            using (priceMissing ? null : File.Create(Path.Combine(company.DirectoryPath, "fuel.bin.lock")))
            {
                var error = Record.Exception(() => CourseFuel.Refill(company.Fuel, meter, 600, ref tank));
                Assert.True(error is IOException || error is InvalidDataException);
            }
            Assert.Equal(367.8, tank);
            Assert.Equal(246m, company.Balance);
            if (priceMissing) File.WriteAllBytes(price, bytes);
            for (int i = 0; i < 2; i++) CourseFuel.Refill(company.Fuel, meter, 600, ref tank);
            var reloaded = new CompanyProfile.Store(root, settings).Active;
            Assert.Equal(218.70m, reloaded.Balance);
            Assert.Single(reloaded.Fuel.Read().Costs);
            Assert.Equal(372, tank, 6);
        }

        [Fact]
        public void NoFuelUsedMeansNoReceipt()
        {
            var company = new CompanyProfile.Store(root, settings).Create("Test");
            double tank = 300;
            Assert.Null(CourseFuel.Refill(company.Fuel, Drive(Guid.NewGuid(), 0.04), 600, ref tank));
            Assert.Null(CourseFuel.Refill(company.Fuel, new CourseMeter(), 600, ref tank));
            Assert.Equal(300, tank);
            Assert.False(File.Exists(Path.Combine(company.DirectoryPath, "fuel.bin")));
        }

        // A save made before this screen: a v2 ledger with paid courses and no fuel file.
        [Fact]
        public void OldSaveWithoutFuelKeepsItsBalance()
        {
            var store = new CompanyProfile.Store(root, settings);
            var company = store.Create("Stara firma");
            var old = store.Accept("etap2-powrot", 0).DeliveryId;
            company.Ledger.ConfirmUnload(old, 246m);
            var before = File.ReadAllBytes(Path.Combine(company.DirectoryPath, "deliveries.bin"));

            var loaded = new CompanyProfile.Store(root, settings).Active;
            Assert.Equal(246m, loaded.Balance);
            Assert.Empty(loaded.Fuel.Read().Costs);
            Assert.Equal(before, File.ReadAllBytes(Path.Combine(loaded.DirectoryPath, "deliveries.bin")));
        }

        static PayoutCard Card() => new PayoutCard
        {
            JustPaid = true, Course = "Opakowania zwrotne", Freight = "24 t ładunku", Payment = 246m, FuelCost = 27.3m,
            FuelLitres = 4.2m, Km = 10.13, Seconds = 1080, Company = "Moja firma", Balance = 218.7m, Saved = true,
            Client = "Składnica Podwiadukt", ClientPaid = 1, ClientNeeded = 3, ClientOfferPay = 295m,
            ClientOffer = PayoutCard.Title("Pełny zestaw opakowań · zakład przy DW678 → magazyn przy węźle Wiadukt"),
            NextTitle = PayoutCard.Title("Palety · magazyn przy węźle Wiadukt → zakład przy DW678"), NextPay = 251m,
            NextClient = "Skrzyniarnia Zagajna", NextAbout = "Składa skrzynie i naprawia palety.", NextMetres = 11.5, WayBack = true
        };

        [Fact]
        public void InterruptedBeforeFirstCheckpointLeavesNoBonusOrOpenOrder()
        {
            var store = new CompanyProfile.Store(root, settings);
            var company = store.Create("Firma");
            for (int i = 0; i < 2; i++)
                store.ConfirmUnload(store.Accept("job", 0), 246m);
            var offers = new OfferAcceptance(store, 0);
            offers.Begin("trailer");
            Assert.True(offers.TryConfirm("job", "trailer", "Cargo24t", id => id));
            var interrupted = offers.Active.DeliveryId;

            var again = new CompanyProfile.Store(root, settings).Active;
            Assert.Equal(company.Id, again.Id);
            Assert.Equal(Game.Core.SaveVersionGate.Result.Missing,
                again.Recovery.Inspect(again.Id, out _, out _, out _));
            Assert.Equal(DeliveryReceipt.Status.Abandoned, DeliveryReceipt.Find(again.ReadDeliveries(), interrupted).State);
            Assert.Equal(DeliveryLedger.Result.UnknownDelivery, again.Ledger.ConfirmUnload(interrupted, 246m));
            Assert.Equal(492m, again.Balance);
        }

        [Fact]
        public void PickupTextDoesNotAllocateAcrossTheWholeApproach()
        {
            Assert.Equal("Załadunek: 200 m, przed Tobą.", PayoutCard.PickupHint(199.9, 0));
            Assert.Equal("Załadunek: 250 m, przed Tobą.", PayoutCard.PickupHint(200.1, 0));
            Assert.Equal("Załadunek: 1500 m, przed Tobą.", PayoutCard.PickupHint(1500, 0));
            long before = GC.GetAllocatedBytesForCurrentThread();
            int length = 0;
            for (int i = 15000; i >= 0; --i) length += PayoutCard.PickupHint(i * 0.1, i).Length;
            long allocated = GC.GetAllocatedBytesForCurrentThread() - before;
            Assert.True(length > 0);
            Assert.Equal(0, allocated);
        }

        [Fact]
        public void ClientQuotesOnlyTheActualPreviousPayment()
        {
            Assert.Empty(ReceiptMoney.LastDelivery(null));
            Assert.Equal("Za ostatnią dostawę zapłaciliśmy 276 zł.", ReceiptMoney.LastDelivery(276m));
            Assert.Equal("Za ostatnią dostawę zapłaciliśmy 120,50 zł.", ReceiptMoney.LastDelivery(120.5m));
            Assert.Contains("+30 zł", ReceiptMoney.MemoryOffer(30m));
        }

        [Fact]
        public void PayoutExplainsBonusWithoutCountingItTwiceAndOffersTheReturn()
        {
            var card = Card();
            card.Payment = 276m;
            card.MemoryBonus = 30m;
            card.NextLastPayment = 251m;
            card.NextBonus = 30m;
            Assert.Equal("+248,70 zł", card.Amount);
            Assert.Equal("276 zł za kurs\n27,30 zł za paliwo", card.Breakdown);
            Assert.Contains(("W tym premia za kurs z pamięci", "30,00 zł"), card.Lines);
            Assert.Contains("zapłaciliśmy 251 zł", card.NextNote);
            Assert.Contains("stracisz tylko premię", card.NextNote);
            card.MemoryBonus = 0;
            card.Payment = 246m;
            Assert.Contains(("Kurs z pamięci", "GPS włączony · bez premii"), card.Lines);
            Assert.Equal("+218,70 zł", card.Amount);
        }

        [Fact]
        public void CardShowsTheWholeCourse()
        {
            var card = Card();
            Assert.Equal("+218,70 zł", card.Amount);
            Assert.Equal("Zysk", card.AmountLabel);
            Assert.Equal("246 zł za kurs\n27,30 zł za paliwo", card.Breakdown);
            Assert.Equal("24 t ładunku", card.Freight);
            Assert.Equal(new[]
            {
                "Paliwo: 4,2 l", "Droga: 10,1 km", "Czas: 18 min"
            }, card.Lines.Select(line => line.Name + ": " + line.Value));
            Assert.Equal("Moja firma   ·   Saldo 218,70 zł", card.CompanyLine);
            Assert.Equal("Zapisano", card.SaveLine);
            Assert.Equal("Składnica Podwiadukt: 1 z 3 dostaw. Jeszcze 2 i dostaniesz zlecenie: " +
                "pełny zestaw opakowań → magazyn przy węźle Wiadukt za 295,00 zł.", card.Goal);
            Assert.Equal("Palety → zakład przy DW678 · 251 zł za kurs", card.NextLine);
            Assert.Equal("Klient: Skrzyniarnia Zagajna. Składa skrzynie i naprawia palety. " +
                "Załadunek 15 m dalej. Wracasz drogą, którą już znasz.", card.NextNote);
        }

        [Fact]
        public void DockResultIsOnlyForTheCurrentPaymentAndNeverChangesIt()
        {
            var card = Card();
            foreach (string result in new[] { "12 cm od osi, kąt 1°.", "Naczepę ustawił placowy." })
            {
                card.DockResult = result;
                Assert.Equal(result, card.DockLine);
                Assert.Equal("+218,70 zł", card.Amount);
                Assert.DoesNotContain(card.Lines, line => line.Name == "Cofanie");
            }
            card.JustPaid = false;
            Assert.NotEqual("Zapisano", card.SaveLine);
            Assert.Null(card.DockLine);
        }

        [Fact]
        public void NetAmountIsIndependentOfTheCompanyBalanceAndCanBeNegative()
        {
            var card = new PayoutCard { Payment = 120m, FuelCost = 34.45m, Balance = 2085.55m };
            Assert.Equal("+85,55 zł", card.Amount);
            Assert.Equal("120 zł za kurs\n34,45 zł za paliwo", card.Breakdown);
            card.FuelCost = 120m;
            Assert.Equal("0,00 zł", card.Amount);
            card.FuelCost = 121.10m;
            Assert.Equal("−1,10 zł", card.Amount);
            Assert.Equal("Strata", card.AmountLabel);
        }

        [Fact]
        public void UnknownValuesAreLeftOut()
        {
            var card = new PayoutCard { Payment = 120m };
            Assert.Null(card.Profit);
            Assert.Equal("Zapłata za kurs", card.AmountLabel);
            Assert.Equal("+120,00 zł", card.Amount);
            Assert.Empty(card.Breakdown);
            Assert.Empty(card.Lines);
            Assert.Equal("", card.Goal);
            Assert.False(card.HasNext);
            Assert.Equal("", card.NextNote);
            Assert.Equal("Firma", card.CompanyLine);
            Assert.NotEqual("Zapisano", card.SaveLine);
            card = Card();
            card.Whole = false;
            Assert.Equal("246 zł za kurs\n27,30 zł za paliwo od wczytania gry", card.Breakdown);
            Assert.Contains(card.Lines, line => line.Name == "Paliwo od wczytania gry");
        }

        [Theory]
        [InlineData(2, true, "Jeszcze 1 ")]
        [InlineData(3, true, "jesteś stałym przewoźnikiem")]
        public void GoalFollowsTheClient(int paid, bool justPaid, string expected)
        {
            var card = Card();
            card.ClientPaid = paid;
            card.JustPaid = justPaid;
            Assert.Contains(expected, card.Goal);
        }

        [Fact]
        public void NoPromiseWithoutAnOffer()
        {
            var card = Card();
            card.ClientPaid = 4;
            Assert.Equal("", card.Goal);
            card.ClientPaid = 1;
            card.ClientOfferPay = null;
            Assert.Equal("", card.Goal);
        }

        [Theory]
        [InlineData(-3, 0, "Miejsce załadunku. Zatrzymaj zestaw.")]
        [InlineData(12, 10, "Załadunek: 15 m, przed Tobą.")]
        [InlineData(12, 350, "Załadunek: 15 m, przed Tobą.")]
        [InlineData(640, 90, "Załadunek: 650 m, po prawej.")]
        [InlineData(640, -90, "Załadunek: 650 m, po lewej.")]
        [InlineData(40, 540, "Załadunek: 40 m, za Tobą.")]
        public void PickupHintIsPlain(double metres, double bearing, string expected) =>
            Assert.Equal(expected, PayoutCard.PickupHint(metres, bearing));

        [Theory]
        [InlineData(20, "poniżej minuty")]
        [InlineData(3599, "1 h 00 min")]
        [InlineData(3900, "1 h 05 min")]
        public void DurationIsReadable(double seconds, string expected) =>
            Assert.Equal(expected, PayoutCard.Duration(seconds));
    }
}
