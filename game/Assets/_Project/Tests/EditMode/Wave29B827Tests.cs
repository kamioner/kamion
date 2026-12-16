using System;
using System.IO;
using Game.Gameplay;
using NUnit.Framework;
using CashEvent = Game.Gameplay.CashReconciliation.CashEvent;

namespace Game.Tests.EditMode
{
    public sealed class Wave29B827Tests
    {
        // WORKING_VALUE: synthetic tank, opening balance, payout and simulation times.
        const decimal Opening = 200m;
        const decimal Payment = 123.45m;

        [TestCase(7)]
        [TestCase(0)]
        public void OpenTripMatchesContinuousDriveAfterTwoReads(int unloadHour)
        {
            string folder = Path.Combine(UnityEngine.Application.dataPath, "..", "..",
                "artifacts", "g29-b827-s25", Guid.NewGuid().ToString("N"));
            try
            {
                string profile = Path.Combine(folder, "profile");
                var settings = EconomySettings.Load(Path.Combine(folder, "EconomySettings.json"));
                var deliveries = new DeliveryLedger(profile);
                var fuel = new FuelLedger(folder, settings);
                var trip = deliveries.Accept("night", Opening);
                var midnight = TimeSpan.FromDays(1);
                var before = midnight - TimeSpan.FromSeconds(1);
                var confirmed = midnight + TimeSpan.FromHours(unloadHour);
                var receipt = fuel.Purchase(Guid.NewGuid(), trip, (long)before.TotalSeconds, 50, 10, 3);
                decimal cost = 3m * settings.FuelPricePerLitre;
                Assert.AreEqual(cost, receipt.Cost);

                // Fork the same open save so both drives use identical event IDs.
                string resume = Directory.CreateDirectory(Path.Combine(folder, "resume")).FullName;
                foreach (string file in Directory.GetFiles(folder))
                    File.Copy(file, Path.Combine(resume, Path.GetFileName(file)));

                var debit = new CashEvent(receipt.ReceiptId, before, -cost);
                var first = CompanyDaySeries.Project(0, Opening, new[] { debit }, midnight);
                Assert.AreEqual(1, first.Count);
                Assert.AreEqual(Opening - cost, first[0].CalculatedClosingPln);
                Assert.AreEqual(DeliveryLedger.Result.Paid, deliveries.ConfirmUnload(trip, Payment));
                var credit = MidnightSettlement.FromConfirmed(deliveries.Read().Deliveries[0], confirmed);
                var continuous = Rows("continuous", debit, credit, receipt);

                string saved = Path.Combine(resume, "profile");
                var resumed = new DeliveryLedger(saved);
                var open = resumed.Read().Deliveries[0];
                Assert.AreEqual(trip, open.Id);
                Assert.IsNull(open.Payment);
                var savedFuel = new FuelLedger(resume, settings).Read();
                Assert.AreEqual(first[0].CalculatedClosingPln, savedFuel.NetBalance(resumed.Read()));
                Assert.AreEqual(DeliveryLedger.Result.Paid, resumed.ConfirmUnload(open.Id, Payment));

                for (int read = 1; read <= 2; read++)
                {
                    var snapshot = new DeliveryLedger(saved).Read();
                    var costs = new FuelLedger(resume, settings).Read();
                    Assert.AreEqual(1, costs.Costs.Count);
                    Assert.AreEqual(1, snapshot.Deliveries.Count);
                    var purchase = costs.Costs[0];
                    var expense = MidnightSettlement.FromConfirmed(purchase);
                    // DeliveryLedger has no clock. Replay the original confirmation time.
                    var income = MidnightSettlement.FromConfirmed(snapshot.Deliveries[0], confirmed);
                    Assert.AreEqual(before, expense.SimulationTime);
                    Assert.AreEqual(confirmed, income.SimulationTime);
                    CollectionAssert.AreEqual(continuous, Rows($"read-{read}", expense, income, purchase));
                    Assert.AreEqual(Opening - cost + Payment, costs.NetBalance(snapshot));
                }

                (Guid tripId, int day, decimal grosze)[] Rows(string mode, CashEvent expense,
                    CashEvent income, FuelLedger.Receipt purchase)
                {
                    var journal = new[] { expense, income };
                    var closed = CompanyDaySeries.Project(0, Opening, journal, midnight);
                    CollectionAssert.AreEqual(first[0].EventIds, closed[0].EventIds);
                    var days = CompanyDaySeries.Project(0, Opening, journal, midnight + midnight);
                    Assert.AreEqual(2, days.Count);
                    CollectionAssert.AreEqual(new[] { purchase.ReceiptId }, days[0].EventIds);
                    CollectionAssert.AreEqual(new[] { trip }, days[1].EventIds);
                    Assert.AreEqual(Opening, days[0].OpeningPln);
                    Assert.AreEqual(Opening - cost, days[1].OpeningPln);
                    var rows = new[]
                    {
                        (purchase.DeliveryId, days[0].SimulationDay, Delta(days[0])),
                        (days[1].EventIds[0], days[1].SimulationDay, Delta(days[1]))
                    };
                    CollectionAssert.AreEqual(new[] { (trip, 0, -cost * 100), (trip, 1, Payment * 100) }, rows);
                    foreach (var row in rows)
                        TestContext.WriteLine($"{mode} confirmed={confirmed} trip={row.Item1} day={row.Item2} gr={row.Item3}");
                    return rows;
                }
            }
            finally
            {
                if (Directory.Exists(folder)) Directory.Delete(folder, true);
            }
        }

        static decimal Delta(CompanyDaySeries.Day day) =>
            (day.CalculatedClosingPln - day.OpeningPln) * 100m;
    }
}
