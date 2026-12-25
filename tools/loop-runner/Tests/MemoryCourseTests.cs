using System;
using System.IO;
using Game.Core;
using Game.Gameplay;
using Xunit;
using Gate = Game.Core.SaveVersionGate.Result;
using Result = Game.Gameplay.DeliveryLedger.Result;

public sealed class MemoryCourseTests : IDisposable
{
    readonly string dir = Directory.CreateTempSubdirectory().FullName;
    readonly Guid profile = Guid.NewGuid();
    string PathToLedger => Path.Combine(dir, "deliveries.bin");
    DeliveryLedger Ledger => new(PathToLedger);
    DeliveryRecovery Session => new(dir);
    public void Dispose() => Directory.Delete(dir, true);

    static string Route(string id) => id;
    void Pay(string name) => Assert.Equal(Result.Paid, Ledger.ConfirmUnload(Ledger.Accept(name, 0), 246m));
    DeliveryFlow Start()
    {
        Pay("job");
        Pay("job");
        var offers = new OfferAcceptance(Ledger, 0);
        offers.Begin("trailer");
        Assert.True(offers.TryConfirm("job", "trailer", "Cargo24t", Route));
        var flow = offers.Active;
        Assert.True(flow.WithoutGps);
        Assert.True(flow.TryApply(flow.DeliveryId, 0, DeliveryFlow.Event.Coupled));
        var point = new DriveCheckpoint { version = 1, tripId = flow.DeliveryId.ToString(),
            roadId = "job", regionId = "a", nextRegionId = "" };
        var terms = new DeliveryRecovery.Binding { profile = profile.ToString(), definition = "job",
            grosz = 24600, tractor = "truck", trailer = "box", preset = "Cargo24t" };
        Assert.Equal(Gate.Allowed, Session.AutoSave(point, flow, terms));
        return flow;
    }

    DeliveryFlow Resume()
    {
        Assert.Equal(Gate.Allowed, Session.Inspect(profile, out _, out var flow, out var terms));
        Assert.Equal(24600, terms.grosz);
        return flow;
    }

    [Fact]
    public void OnlyTwoSettlementsUnlockTheSameDirectionAndOptInIsRequired()
    {
        Pay("job");
        Pay("back");
        var pending = Ledger.Accept("job", 0);
        Assert.Throws<InvalidOperationException>(() => Ledger.Accept("job", 0, Route));
        Ledger.Abandon(pending);
        Assert.False(Ledger.Read().KnowsRoute("job", Route));
        Pay("job");
        Assert.True(Ledger.Read().KnowsRoute("job", Route));
        Assert.False(Ledger.Read().KnowsRoute("back", Route));
        Pay("job");
        Assert.Equal(4 * 246m, Ledger.Read().Balance);
    }

    [Theory]
    [InlineData(true, 246)]
    [InlineData(false, 276)]
    public void RestartThenUseMapOrFinishByMemory(bool map, int expected)
    {
        var stale = Start();
        var resumed = Resume();
        Assert.True(resumed.WithoutGps);
        var id = resumed.DeliveryId;
        if (map)
        {
            resumed.EnableGps(Ledger);
            resumed.EnableGps(Ledger);
            Assert.False(resumed.WithoutGps);
        }
        // Simulate recovery from the backup without another checkpoint.
        File.Delete(PathToLedger);
        Assert.Equal(!map, Resume().WithoutGps);
        Assert.Equal(Result.Paid, Ledger.ConfirmUnload(id, 246, stale.BonusGrosz == 0));
        Assert.Equal(DeliveryFlow.Stage.Unloaded, Resume().Current);
        Assert.False(Resume().WithoutGps);
        Ledger.UseGps(id);
        Assert.Equal(Result.AlreadyPaid, Ledger.ConfirmUnload(id, 999));
        var receipt = DeliveryReceipt.Find(Ledger.Read(), id);
        Assert.Equal((decimal)expected, receipt.Payment);
        Assert.Equal(expected - 246m, receipt.MemoryBonus);
        Assert.Equal(492m + expected, Ledger.Read().Balance);
    }

    [Fact]
    public void AbandonAndRestartCannotPayOrTransferTheBonus()
    {
        var id = Start().DeliveryId;
        Assert.Equal(Result.Abandoned, Ledger.Abandon(id));
        Assert.Equal(DeliveryFlow.Stage.Abandoned, Resume().Current);
        Assert.False(Resume().WithoutGps);
        Assert.Equal(Result.UnknownDelivery, Ledger.ConfirmUnload(id, 246));
        Pay("job");
        Assert.Equal(738m, Ledger.Read().Balance);
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public void DockCheckpointAndInterruptedBonusPaymentResumeExactlyOnce(bool gps, bool published)
    {
        var flow = Start();
        if (gps) flow.EnableGps(Ledger);
        Assert.Equal(Gate.Allowed, Session.Inspect(profile, out var point, out _, out var terms));
        terms.landmarksSeen = 5;
        var id = flow.DeliveryId;
        Assert.True(flow.TryApply(id, 1, DeliveryFlow.Event.DockReached));
        Assert.Equal(Gate.Allowed, Session.AutoSave(point, flow, terms));
        var cut = published ? DeliveryFiles.Step.Published : DeliveryFiles.Step.Prepared;
        DeliveryFiles.Probe = (path, step) =>
        {
            if (path == PathToLedger && step == cut) throw new IOException();
        };
        try { Assert.Throws<IOException>(() => Ledger.ConfirmUnload(id, 246, gps)); }
        finally { DeliveryFiles.Probe = null; }

        Assert.Equal(Gate.Allowed, Session.Inspect(profile, out _, out var resumed, out var saved));
        Assert.Equal(5, saved.landmarksSeen);
        Assert.Equal(published ? DeliveryFlow.Stage.Unloaded : DeliveryFlow.Stage.AtDock, resumed.Current);
        Assert.Equal(published ? Result.AlreadyPaid : Result.Paid, Ledger.ConfirmUnload(id, 246, gps));
        File.Delete(PathToLedger);
        Assert.Equal(DeliveryFlow.Stage.Unloaded, Resume().Current);
        Assert.Equal(Result.AlreadyPaid, Ledger.ConfirmUnload(id, 999, !gps));
        var snapshot = Ledger.Read();
        var receipt = DeliveryReceipt.Find(snapshot, id);
        Assert.Equal(gps ? 0m : 30m, receipt.MemoryBonus);
        Assert.Equal(gps ? 246m : 276m, receipt.Payment);
        Assert.Equal(492m + receipt.Payment, snapshot.Balance);
    }

    [Fact]
    public void RecheckWhileDrivingDoesNotAllocate()
    {
        var flow = Start();
        int frames = 0;
        for (int i = 0; i < 1000; i++) if (flow.WithoutGps) frames++;
        long before = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < 100000; i++) if (flow.WithoutGps) frames++;
        long allocated = GC.GetAllocatedBytesForCurrentThread() - before;
        Assert.Equal(101000, frames);
        Assert.Equal(0, allocated);
    }

    [Fact]
    public void InterruptedGpsWriteRetriesAtNextSave()
    {
        var flow = Start();
        using (File.Open(PathToLedger + ".lock", FileMode.Open, FileAccess.ReadWrite, FileShare.None))
            Assert.Throws<IOException>(() => flow.EnableGps(Ledger));
        flow.FlushGps(Ledger);
        Assert.False(Resume().WithoutGps);
        Assert.Equal(0, Resume().BonusGrosz);
    }

    [Fact]
    public void GpsAvailableEvenWhenLedgerLockedAtMapOpen()
    {
        var flow = Start();
        using (File.Open(PathToLedger + ".lock", FileMode.Open, FileAccess.ReadWrite, FileShare.None))
            Assert.Throws<IOException>(() => flow.EnableGps(Ledger));
        Assert.False(flow.WithoutGps);
        Assert.Equal(Result.Paid, Ledger.ConfirmUnload(flow.DeliveryId, 246, flow.BonusGrosz == 0));
        Assert.Equal(738m, Ledger.Read().Balance);
    }
}
