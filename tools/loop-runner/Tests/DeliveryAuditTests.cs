using System;
using System.IO;
using Game.Core;
using Game.Core.Settings;
using Game.Gameplay;
using Xunit;
using Gate = Game.Core.SaveVersionGate.Result;
using Payment = Game.Gameplay.DeliveryLedger.Result;

public sealed class DeliveryAuditTests : IDisposable
{
    readonly Xunit.Abstractions.ITestOutputHelper output;
    public DeliveryAuditTests(Xunit.Abstractions.ITestOutputHelper output) => this.output = output;

    readonly string dir = Directory.CreateTempSubdirectory().FullName;
    string FileName => Path.Combine(dir, "deliveries.bin");
    DeliveryLedger Open() => new DeliveryLedger(FileName);
    public void Dispose() => Directory.Delete(dir, true);

    [Fact]
    public void TripRestartsAtDockAndAfterPayment()
    {
        var offers = new BackhaulIndex(new[] { ("out", "a", "b", true), ("back", "b", "a", true) });
        string offer = Assert.Single(offers.Find("a", "b"));
        const decimal opening = 320m, agreed = 100m;
        Guid id = Open().Accept(offer, opening);

        DeliveryFlow Restart(DeliveryFlow.Stage expected, string road, out DriveCheckpoint saved)
        {
            Assert.Equal(Gate.Allowed, new DeliveryRecovery(dir).Restore(out saved, out var resumed));
            Assert.Equal(id, Guid.Parse(saved.tripId));
            Assert.Equal(road, saved.roadId);
            Assert.Equal(id, resumed.DeliveryId);
            Assert.Equal(offer, resumed.DefinitionId);
            Assert.Equal(expected, resumed.Current);
            var snapshot = Open().Read();
            Assert.Equal(id, Assert.Single(snapshot.Deliveries).Id);
            var receipt = DeliveryReceipt.Find(snapshot, id);
            bool paid = expected == DeliveryFlow.Stage.Unloaded;
            Assert.Equal(paid ? DeliveryReceipt.Status.Paid : DeliveryReceipt.Status.Pending, receipt.State);
            Assert.Equal(paid ? agreed : (decimal?)null, receipt.Payment);
            Assert.Equal(paid ? agreed : 0m, snapshot.Balance - opening);
            output.WriteLine($"{id} {resumed.Current} saldo {snapshot.Balance} PLN, wypłata {receipt.Payment ?? 0m} PLN");
            return resumed;
        }
        var flow = new DeliveryFlow(id, offer);
        Assert.True(flow.TryApply(id, 0, DeliveryFlow.Event.Coupled));
        var fuel = FuelQuote.Calculate(100, 90, 20, 5m).Value;
        Assert.Equal(10, fuel.AddedLitres);
        Assert.Equal(50m, fuel.CostPln);
        // The fuel quote is informational. No expenses are booked.
        var point = new DriveCheckpoint { version = 1, tripId = id.ToString(), regionId = "r", roadId = "road", nextRegionId = "" };
        Assert.Equal(Gate.Allowed, new DeliveryRecovery(dir).AutoSave(point, flow));
        var driving = Restart(DeliveryFlow.Stage.Driving, "road", out var resumedPoint);
        Assert.True(driving.TryApply(id, 1, DeliveryFlow.Event.DockReached));
        point = resumedPoint;
        point.roadId = "dock";
        point.tractor.east = 12;
        point.trailer.east = 4;
        Assert.Equal(Gate.Allowed, new DeliveryRecovery(dir).AutoSave(point, driving));
        var dock = Restart(DeliveryFlow.Stage.AtDock, "dock", out var restored);
        Assert.Equal(12, restored.tractor.east);
        Assert.Equal(4, restored.trailer.east);
        Assert.True(dock.TryApply(id, 2, DeliveryFlow.Event.UnloadConfirmed));
        Assert.Equal(Payment.Paid, Open().ConfirmUnload(id, agreed));
        // Process stops before another AutoSave. Disk checkpoint still says AtDock.
        Restart(DeliveryFlow.Stage.Unloaded, "dock", out _);
        Assert.Equal(Payment.AlreadyPaid, Open().ConfirmUnload(id, 999));
        string back = Assert.Single(offers.Find("b", "a"));
        Guid next = Open().Accept(back, 0);
        Assert.NotEqual(Guid.Empty, next);
        Assert.NotEqual(id, next);
        var final = Open().Read();
        Assert.Equal(2, final.Deliveries.Count);
        Assert.Equal(id, Assert.Single(final.Deliveries, d => d.Payment.HasValue).Id);
        Assert.Equal(agreed, DeliveryReceipt.Find(final, id).Payment);
        Assert.Equal(back, Assert.Single(final.Deliveries, d => d.Id == next).DefinitionId);
        Assert.Equal(DeliveryReceipt.Status.Pending, DeliveryReceipt.Find(final, next).State);
        Assert.Equal(agreed, final.Balance - opening);
        output.WriteLine($"Powrót {next}, saldo {opening} -> {final.Balance} PLN, jedna wypłata {agreed} PLN");
    }

    [Fact]
    public void PaymentBitFlipAndMissingPrimaryRecoverWithoutSecondPayment()
    {
        var id = Open().Accept("a", 0);
        Open().ConfirmUnload(id, 100);
        var data = File.ReadAllBytes(FileName);
        uint crc = uint.MaxValue;
        foreach (byte value in data[..^4])
        {
            crc ^= value;
            for (int bit = 0; bit < 8; bit++)
                crc = (crc >> 1) ^ ((crc & 1) == 0 ? 0u : 0xedb88320u);
        }
        Assert.Equal(~crc, BitConverter.ToUInt32(data, data.Length - 4));
        data[^20] ^= 1;
        File.WriteAllBytes(FileName, data);
        Assert.Equal(100m, Open().Read().Balance);
        File.Delete(FileName);
        Assert.Equal(Payment.AlreadyPaid, Open().ConfirmUnload(id, 101));
        File.WriteAllBytes(FileName, data);
        File.WriteAllBytes(FileName + ".bak", data);
        Assert.Throws<InvalidDataException>(() => Open().Read());
    }

    [Fact]
    public void LegacyInterruptedMigrationAndLimits()
    {
        var id = Guid.NewGuid();
        using (var w = new BinaryWriter(File.Create(FileName)))
        {
            w.Write(1); w.Write(8m); w.Write(1); w.Write(id.ToByteArray()); w.Write("łódź"); w.Write(false);
        }
        var original = File.ReadAllBytes(FileName);
        using (File.Create(FileName + ".lock"))
            Assert.Throws<IOException>(() => Open().ConfirmUnload(id, 2));
        using (File.Create(FileName + ".tmp"))
            Assert.Throws<IOException>(() => Open().ConfirmUnload(id, 2));
        Assert.Equal(original, File.ReadAllBytes(FileName));
        Assert.Equal(Payment.Paid, Open().ConfirmUnload(id, 2));
        Assert.Equal(2, BitConverter.ToInt32(File.ReadAllBytes(FileName)));
        Assert.Equal(10m, Open().Read().Balance);
        File.Delete(FileName + ".bak");
        File.WriteAllBytes(FileName, original[..30]);
        Assert.Throws<InvalidDataException>(() => Open().Read());
        BitConverter.GetBytes(int.MaxValue).CopyTo(original, 20);
        File.WriteAllBytes(FileName, original);
        Assert.Throws<InvalidDataException>(() => Open().Read());
    }

    [Theory]
    [InlineData("{\"version\":2,\"version\":1}")]
    [InlineData("{\"version\":1,\"vers\\u0069on\":2}")]
    [InlineData("{\"version\":1,\"tractor\":{\"east\":1,\"e\\u0061st\":2}}")]
    public void DuplicateKeys(string text)
    {
        Assert.Equal(Gate.Invalid, SaveVersionGate.Check(text, 1));
        Assert.Null(UserJson.ReadObjectOrNull(text));
    }

    [Fact]
    public void EmbeddedDuplicateBlocksRestoreAndOverwrite()
    {
        var id = Open().Accept("a", 0);
        var flow = new DeliveryFlow(id, "a");
        var point = new DriveCheckpoint { version = 1, tripId = id.ToString(), regionId = "r",
            roadId = "dock", nextRegionId = "" };
        string checkpoint = point.ToJson().Insert(1, "\"vers\\u0069on\":2,");
        string json = System.Text.Json.JsonSerializer.Serialize(new { version = 1, checkpoint, stage = "AwaitingCoupling" });
        string path = Path.Combine(dir, DeliveryRecovery.FileName);
        File.WriteAllText(path, json);
        var recovery = new DeliveryRecovery(dir);
        Assert.Equal(Gate.Invalid, recovery.Restore(out _, out _));
        Assert.Equal(Gate.Invalid, recovery.AutoSave(point, flow));
        Assert.Equal(json, File.ReadAllText(path));
    }

    [Fact]
    public void SettingsBusyAndBackup()
    {
        var store = new PcSettingsStore(dir);
        var data = PcSettingsData.Defaults();
        store.Save(data);
        var original = File.ReadAllText(store.FilePath);
        using (File.Open(store.FilePath + ".lock", FileMode.OpenOrCreate, FileAccess.Write, FileShare.None))
        {
            store.Load(out var busy);
            Assert.Equal(PcSettingsLoadReport.Origin.File, busy.Source);
            Assert.Throws<IOException>(() => store.Save(data));
        }
        using (File.Open(store.FilePath, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
            Assert.Throws<IOException>(() => store.Save(data));
        Assert.Equal(original, File.ReadAllText(store.FilePath));
        data.hudScale = 1.1f;
        store.Save(data);
        Assert.Equal(original, File.ReadAllText(store.BackupPath));
        File.WriteAllText(store.FilePath, "{");
        store.Load(out var report);
        Assert.Equal(PcSettingsLoadReport.Origin.Backup, report.Source);
        Assert.True(report.Corrupt);
    }
}
