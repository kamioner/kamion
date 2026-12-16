using System;
using System.IO;
using System.Text.RegularExpressions;
using Game.Gameplay;
using NUnit.Framework;
using UnityEngine;

public sealed class Wave26B705Tests
{
    // WORKING_VALUE: all sample payments, prices, volumes and times.
    string directory;
    DeliveryLedger deliveries;
    Guid id;

    [SetUp]
    public void SetUp()
    {
        directory = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        deliveries = new DeliveryLedger(Path.Combine(directory, "deliveries.bin"));
        id = deliveries.Accept("sample", 0m);
    }

    [TearDown]
    public void TearDown() => Directory.Delete(directory, true);

    EconomySettings CopySettings(string price)
    {
        string path = Path.Combine(directory, "EconomySettings.json");
        string json = Resources.Load<TextAsset>("EconomySettings").text;
        File.WriteAllText(path, Regex.Replace(json, @"""fuelPricePerLitre""\s*:\s*""[^""]+""",
            "\"fuelPricePerLitre\":\"" + price + "\""));
        return EconomySettings.Load(path);
    }

    TripNetSummary Read(FuelLedger fuel) =>
        new TripNetSummary(DeliveryReceipt.Find(deliveries.Read(), id), fuel.Read());

    [TestCase(20, 2, "20,00 PLN", "13,00 PLN", "7,00 PLN")]
    [TestCase(10, 2, "10,00 PLN", "13,00 PLN", "-3,00 PLN")]
    [TestCase(10, 0, "10,00 PLN", "0,00 PLN", "10,00 PLN")]
    [TestCase(null, 2, "brak płatności", "13,00 PLN", "—")]
    [TestCase(13, 2, "13,00 PLN", "13,00 PLN", "0,00 PLN")]
    public void ReceiptText(int? payment, int litres, string paid, string cost, string result)
    {
        var settings = CopySettings("6.50");
        var fuel = new FuelLedger(directory, settings);
        if (litres > 0) fuel.Purchase(Guid.NewGuid(), id, 1, 100, 0, litres);
        if (payment.HasValue) deliveries.ConfirmUnload(id, payment.Value);
        var summary = Read(fuel);
        Assert.AreEqual(payment.HasValue, summary.Profit.HasValue);
        string text = summary.FormatPolish(settings);
        TestContext.WriteLine(text);
        Assert.AreEqual($"Zapłata: {paid}\nPaliwo: {cost}\nWynik: {result}", text);
    }

    [Test]
    public void HistoricalCostsSurviveRepricingAndOtherDelivery()
    {
        var fuel = new FuelLedger(directory, CopySettings("6.50"));
        fuel.Purchase(Guid.NewGuid(), id, 1, 100, 0, 1.25);
        fuel.Purchase(Guid.NewGuid(), id, 2, 100, 1.25, 2);
        deliveries.ConfirmUnload(id, 30m);
        var before = Read(fuel);
        Assert.AreEqual(21.125m, before.FuelCost);
        Assert.AreEqual(8.875m, before.Profit);

        var updated = new FuelLedger(directory, CopySettings("8.00"));
        var other = deliveries.Accept("sample", 0m);
        Assert.AreEqual(40m, updated.Purchase(Guid.NewGuid(), other, 3, 100, 0, 5).Cost);
        var after = Read(updated);
        Assert.AreEqual(before.FuelCost, after.FuelCost);
        Assert.AreEqual(before.Profit, after.Profit);
    }
}
