using System;
using System.IO;
using Game.Gameplay;
using Xunit;
using Game.Core;
using Gate = Game.Core.SaveVersionGate.Result;
using Step = Game.Gameplay.DeliveryFiles.Step;

public sealed class DeliveryCrashTests : IDisposable
{
    readonly string dir = Directory.CreateTempSubdirectory().FullName;
    public void Dispose() => Directory.Delete(dir, true);
    string Book => Path.Combine(dir, "deliveries.bin");
    DeliveryLedger Ledger => new(Book);

    static void Interrupt(string file, Step step, Action write)
    {
        DeliveryFiles.Probe = (path, at) =>
        {
            if (path == file && at == step)
                throw new IOException("Brak miejsca na dysku", unchecked((int)0x80070070));
        };
        try { Assert.Equal(0x70, Assert.Throws<IOException>(write).HResult & 0xffff); }
        finally { DeliveryFiles.Probe = null; }
    }

    [Theory]
    [InlineData(0), InlineData(1), InlineData(2), InlineData(3), InlineData(4), InlineData(5)]
    public void InterruptPaymentAndRetry(int cut)
    {
        var id = Ledger.Accept("job", 80);
        Interrupt(Book, (Step)cut, () => Ledger.ConfirmUnload(id, 120));
        bool paid = cut >= (int)Step.Published;
        Assert.Equal(paid ? 200 : 80, Ledger.Read().Balance);
        Assert.Equal(File.ReadAllBytes(Book), File.ReadAllBytes(Book + ".bak"));
        Assert.Equal(paid ? DeliveryLedger.Result.AlreadyPaid : DeliveryLedger.Result.Paid,
            Ledger.ConfirmUnload(id, 120));
        File.Delete(Book);
        Assert.Equal(DeliveryLedger.Result.AlreadyPaid, Ledger.ConfirmUnload(id, 999));
        Assert.Equal(200, Ledger.Read().Balance);
        Assert.Equal(120, Assert.Single(Ledger.Read().Deliveries).Payment);
    }

    [Fact]
    public void CannotAcknowledgePaymentUntilBackupPublished()
    {
        var id = Ledger.Accept("job", 0);
        using (File.Open(Book + ".bak", FileMode.Open, FileAccess.Read, FileShare.None))
        {
            Assert.ThrowsAny<IOException>(() => Ledger.ConfirmUnload(id, 120));
            Assert.ThrowsAny<IOException>(() => Ledger.ConfirmUnload(id, 120));
        }
        Assert.Equal(DeliveryLedger.Result.AlreadyPaid, Ledger.ConfirmUnload(id, 120));
        Assert.Equal(File.ReadAllBytes(Book), File.ReadAllBytes(Book + ".bak"));
    }

    readonly Guid owner = Guid.NewGuid();
    DeliveryRecovery Session => new(dir);
    string FileName => Path.Combine(dir, DeliveryRecovery.FileName);

    void Save(Guid id, int lane)
    {
        var point = new DriveCheckpoint { version = 1, tripId = id.ToString("N"),
            regionId = "r", roadId = "job", lane = lane, nextRegionId = "" };
        var terms = new DeliveryRecovery.Binding { profile = owner.ToString("N"), tractor = "truck",
            trailer = "box", definition = "job", preset = "Cargo24t", grosz = 12000 };
        Assert.Equal(Gate.Allowed, Session.AutoSave(point, new DeliveryFlow(id, "job"), terms));
    }

    [Theory]
    [InlineData(0), InlineData(1), InlineData(2), InlineData(3), InlineData(4), InlineData(5)]
    public void InterruptCheckpointAndRetry(int cut)
    {
        var id = Ledger.Accept("job", 80);
        Save(id, 1);
        Interrupt(FileName, (Step)cut, () => Save(id, 2));
        Assert.Equal(Gate.Allowed, Session.Inspect(owner, out var saved, out var trip, out _));
        Assert.Equal(id, trip.DeliveryId);
        Assert.Equal(cut >= (int)Step.Published ? 2 : 1, saved.lane);
        Assert.Equal(File.ReadAllBytes(FileName), File.ReadAllBytes(FileName + ".bak"));
        Save(id, 3);
        Assert.Equal(Gate.Allowed, Session.Restore(out var next, out _));
        Assert.Equal(3, next.lane);
    }

    [Theory]
    [InlineData(false, false), InlineData(false, true), InlineData(true, false), InlineData(true, true)]
    public void RepairEvenFirstCheckpointAndRespectPayment(bool missing, bool paid)
    {
        var id = Ledger.Accept("job", 80);
        Save(id, 1);
        if (paid) Ledger.ConfirmUnload(id, 120);
        var original = File.ReadAllBytes(FileName);
        if (missing) File.Delete(FileName);
        else File.WriteAllText(FileName, File.ReadAllText(FileName).Replace("Cargo24t", "Gross40t"));
        Assert.Equal(Gate.Allowed, Session.Inspect(owner, out var point, out var trip, out var terms));
        Assert.Equal(id, trip.DeliveryId);
        Assert.Equal(1, point.lane);
        Assert.Equal(12000, terms.grosz);
        Assert.Equal(paid ? DeliveryFlow.Stage.Unloaded : DeliveryFlow.Stage.AwaitingCoupling, trip.Current);
        Assert.Equal(original, File.ReadAllBytes(FileName));
        Assert.Equal(original, File.ReadAllBytes(FileName + ".bak"));
        File.Delete(FileName);
        Save(id, 2);
        File.WriteAllText(FileName, "{");
        Assert.Equal(Gate.Allowed, Session.Restore(out point, out _));
        Assert.Equal(2, point.lane);
    }

    [Fact]
    public void NoOverwriteOfNewerVersionOrForeignOrStaleBackup()
    {
        var first = Ledger.Accept("job", 0);
        Save(first, 1);
        var future = File.ReadAllText(FileName).Replace("\"version\":1", "\"version\":2");
        File.WriteAllText(FileName, future);
        Assert.Equal(Gate.Future, Session.Inspect(owner, out _, out _, out _));
        Assert.Equal(future, File.ReadAllText(FileName));
        File.Delete(FileName);
        Assert.Equal(Gate.Invalid, Session.Inspect(Guid.NewGuid(), out _, out _, out _));
        Ledger.ConfirmUnload(first, 120);
        var second = Ledger.Accept("job", 0);
        Assert.Equal(Gate.Invalid, Session.Inspect(owner, out _, out _, out _));
        Assert.False(File.Exists(FileName));
        Assert.Equal(DeliveryReceipt.Status.Pending, DeliveryReceipt.Find(Ledger.Read(), second).State);
        File.WriteAllText(FileName + ".bak", "{}");
        Assert.Equal(Gate.Invalid, Session.Inspect(owner, out _, out _, out _));
        Assert.False(File.Exists(FileName));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void BackupSurvivesRollbackOfAnInterruptedReturnJob(bool missing)
    {
        var folder = Directory.CreateDirectory(Path.Combine(dir, owner.ToString("N"))).FullName;
        var ledger = new DeliveryLedger(Path.Combine(folder, "deliveries.bin"));
        var recovery = new DeliveryRecovery(folder);
        var paid = ledger.Accept("etap2-powrot", 0);
        var point = new DriveCheckpoint { version = 1, regionId = "dw669-wiadukt",
            roadId = "etap2-powrot", nextRegionId = "", tripId = paid.ToString("N") };
        var terms = new DeliveryRecovery.Binding { profile = owner.ToString("N"), tractor = "truck",
            trailer = "box", definition = point.roadId, preset = "Cargo24t", grosz = 24600 };
        Assert.Equal(Gate.Allowed, recovery.AutoSave(point, new DeliveryFlow(paid, point.roadId), terms));
        ledger.ConfirmUnload(paid, 246m);
        File.WriteAllText(Path.Combine(folder, "dispatch.active"), "");
        var next = ledger.Accept("etap2-tam", 0);
        Assert.Equal(Gate.Allowed, recovery.Inspect(owner, out _, out var restored, out _));
        Assert.Equal(paid, restored.DeliveryId);
        Assert.Equal(DeliveryReceipt.Status.Abandoned, DeliveryReceipt.Find(ledger.Read(), next).State);
        var primary = Path.Combine(folder, DeliveryRecovery.FileName);
        var backup = File.ReadAllBytes(primary + ".bak");
        if (missing) File.Delete(primary);
        else File.WriteAllText(primary, "{");
        // Without evidence of the interrupted dispatch, fail closed on an earlier backup.
        var marker = Path.Combine(folder, "dispatch.active");
        File.Delete(marker);
        Assert.Equal(Gate.Invalid, recovery.Inspect(owner, out _, out _, out _));
        Assert.Equal(missing, !File.Exists(primary));
        File.WriteAllText(marker, "");
        Assert.Equal(Gate.Allowed, new DeliveryRecovery(folder).Inspect(owner, out _, out restored, out _));
        Assert.Equal(paid, restored.DeliveryId);
        Assert.Equal(DeliveryFlow.Stage.Unloaded, restored.Current);
        Assert.Equal(backup, File.ReadAllBytes(primary));
        Assert.Equal(DeliveryLedger.Result.AlreadyPaid, ledger.ConfirmUnload(paid, 999));
        Assert.Equal(246m, ledger.Read().Balance);
    }

    [Fact]
    public void DockShowsRecoveredPaymentOnlyUntilTheNextLiveJob()
    {
        var id = Ledger.Accept("job", 0);
        Save(id, 1);
        Ledger.ConfirmUnload(id, 246m);
        var next = Ledger.Accept("return", 0);
        Ledger.Abandon(next);
        Assert.Equal(Gate.Allowed, Session.Inspect(owner, out _, out var current, out _));
        Assert.Equal(DeliveryFlow.Stage.Unloaded, current.Current);
        var receipt = DeliveryReceipt.ForDock(Ledger.Read(), current);
        Assert.Equal(id, receipt.Id);
        Assert.Equal(246m, receipt.Payment);
        Ledger.Accept("return", 0);
        Assert.Null(DeliveryReceipt.ForDock(Ledger.Read(), current));
        Assert.Equal(246m, Ledger.Read().Balance);
    }

    [Fact]
    public void EarlierBuildStoppedBetweenPaymentAndBackup()
    {
        var id = Ledger.Accept("job", 80);
        var unpaid = File.ReadAllBytes(Book);
        Ledger.ConfirmUnload(id, 120);
        File.WriteAllBytes(Book + ".bak", unpaid);
        Assert.Equal(DeliveryLedger.Result.AlreadyPaid, Ledger.ConfirmUnload(id, 999));
        File.Delete(Book);
        Assert.Equal(200, Ledger.Read().Balance);
        Assert.Equal(120, Assert.Single(Ledger.Read().Deliveries).Payment);
    }

    [Fact]
    public void BlockedFirstBackupKeepsTheCommittedLedgerReadable()
    {
        var blocked = Directory.CreateDirectory(Book + ".bak");
        Assert.Equal(Gate.Missing, Session.Inspect(owner, out _, out _, out _));
        Assert.ThrowsAny<IOException>(() => Ledger.Accept("job", 80));
        var entry = Assert.Single(Ledger.Read().Deliveries);
        blocked.Delete();
        Assert.Equal(DeliveryLedger.Result.Abandoned, Ledger.Abandon(entry.Id));
        Assert.Equal(File.ReadAllBytes(Book), File.ReadAllBytes(Book + ".bak"));
    }

    [Fact]
    public void VersionOneCheckpointWithoutBindingOrFingerprintLoadsWithoutRewrite()
    {
        var id = Ledger.Accept("job", 80);
        var point = new DriveCheckpoint { version = 1, tripId = id.ToString(),
            roadId = "job", regionId = "r", nextRegionId = "", lane = 3 };
        var legacy = System.Text.Json.JsonSerializer.Serialize(new
        {
            version = 1, stage = "Driving", checkpoint = point.ToJson()
        });
        File.WriteAllText(FileName, legacy);
        Assert.Equal(Gate.Allowed, Session.Restore(out var saved, out var trip, out var integrity));
        Assert.Equal(SaveCohort.Integrity.LegacyWithoutFingerprint, integrity);
        Assert.Equal(DeliveryFlow.Stage.Driving, trip.Current);
        Assert.Equal(id, trip.DeliveryId);
        Assert.Equal(3, saved.lane);
        Assert.Equal(legacy, File.ReadAllText(FileName));
    }

    [Theory]
    [InlineData(0), InlineData(1), InlineData(2), InlineData(3), InlineData(4), InlineData(5)]
    public void FirstCheckpointAfterPreviousPayout(int cut)
    {
        var folder = Directory.CreateDirectory(Path.Combine(dir, owner.ToString("N"))).FullName;
        var ledger = new DeliveryLedger(Path.Combine(folder, "deliveries.bin"));
        var recovery = new DeliveryRecovery(folder);
        void Start(Guid id)
        {
            var point = new DriveCheckpoint { version = 1, tripId = id.ToString("N"),
                regionId = "r", roadId = "job", nextRegionId = "" };
            var terms = new DeliveryRecovery.Binding { profile = owner.ToString("N"), tractor = "truck",
                trailer = "box", definition = "job", preset = "Cargo24t", grosz = 12000 };
            Assert.Equal(Gate.Allowed, recovery.AutoSave(point, new DeliveryFlow(id, "job"), terms));
        }
        var previous = ledger.Accept("job", 80);
        Start(previous);
        ledger.ConfirmUnload(previous, 120);
        File.WriteAllText(Path.Combine(folder, "dispatch.active"), "");
        var next = ledger.Accept("job", 0);
        Interrupt(Path.Combine(folder, DeliveryRecovery.FileName), (Step)cut, () => Start(next));
        bool published = cut >= (int)Step.Published;
        for (int i = 0; i < 2; ++i)
        {
            Assert.Equal(Gate.Allowed, new DeliveryRecovery(folder).Inspect(owner, out _, out var current, out _));
            Assert.Equal(published ? next : previous, current.DeliveryId);
            Assert.Equal(published ? DeliveryFlow.Stage.AwaitingCoupling : DeliveryFlow.Stage.Unloaded, current.Current);
            Assert.Equal(!published, ledger.Read().Deliveries[1].IsAbandoned);
            Assert.Equal(200, ledger.Read().Balance);
        }
    }
}
