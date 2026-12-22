using System;
using System.IO;
using Game.Core;
using Game.Gameplay;
using Xunit;
using Gate = Game.Core.SaveVersionGate.Result;
using Payment = Game.Gameplay.DeliveryLedger.Result;

public sealed class PetlaRepairTests : IDisposable
{
    readonly string dir = Directory.CreateTempSubdirectory().FullName;
    readonly Guid profile = Guid.NewGuid();
    string LedgerPath => Path.Combine(dir, "deliveries.bin");
    DeliveryLedger Ledger => new(LedgerPath);
    DeliveryRecovery Recovery => new(dir);
    public void Dispose() => Directory.Delete(dir, true);

    [Fact]
    public void AbandonPendingDeliveryLeavesBalanceUnchangedAndPreventsPayment()
    {
        const decimal opening = 100m;
        var paidId = Ledger.Accept("paid-job", opening);
        Assert.Equal(Payment.Paid, Ledger.ConfirmUnload(paidId, 50m));
        Assert.Equal(2, BitConverter.ToInt32(File.ReadAllBytes(LedgerPath)));

        var abandonedId = Ledger.Accept("abandoned-job", 0m);
        Assert.Equal(2, BitConverter.ToInt32(File.ReadAllBytes(LedgerPath)));
        Assert.Equal(Payment.Abandoned, Ledger.Abandon(abandonedId));
        Assert.Equal(3, BitConverter.ToInt32(File.ReadAllBytes(LedgerPath)));
        Assert.Equal(Payment.Abandoned, Ledger.Abandon(abandonedId)); // idempotent
        Assert.Equal(Payment.AlreadyPaid, Ledger.Abandon(paidId));
        Assert.Equal(Payment.UnknownDelivery, Ledger.ConfirmUnload(abandonedId, 999m));
        Assert.Equal(Payment.UnknownDelivery, Ledger.Abandon(Guid.NewGuid()));

        var snap = Ledger.Read();
        Assert.Equal(opening + 50m, snap.Balance);
        var abandonedReceipt = DeliveryReceipt.Find(snap, abandonedId);
        Assert.Equal(DeliveryReceipt.Status.Abandoned, abandonedReceipt.State);
        Assert.Null(abandonedReceipt.Payment);
        Assert.Contains(snap.Deliveries, d => d.Id == abandonedId && d.IsAbandoned && !d.Payment.HasValue);
        Assert.Equal(DeliveryReceipt.Status.Paid, DeliveryReceipt.Find(snap, paidId).State);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void AbandonPromotesRecoveryAndAllowsNextDelivery(bool rewrite)
    {
        var first = Ledger.Accept("dw669-palety", 0m);
        var flow = new DeliveryFlow(first, "dw669-palety");
        flow.TryApply(first, 0, DeliveryFlow.Event.Coupled);
        var point = new DriveCheckpoint
        {
            version = DriveCheckpoint.CurrentVersion, tripId = first.ToString("N"),
            regionId = "dw669-bacieczki", roadId = "dw669-palety", nextRegionId = ""
        };
        var terms = new DeliveryRecovery.Binding
        {
            profile = profile.ToString("N"), definition = "dw669-palety",
            grosz = 24300, leg = 0, tractor = "truck", trailer = "box", preset = "Cargo24t"
        };
        Assert.Equal(Gate.Allowed, Recovery.AutoSave(point, flow, terms));

        // Simulate crash immediately after ledger.Abandon before delivery.json is rewritten.
        Assert.Equal(Payment.Abandoned, Ledger.Abandon(first));
        Assert.Equal(Gate.Allowed, Recovery.Inspect(profile, out _, out var promoted, out _));
        Assert.Equal(DeliveryFlow.Stage.Abandoned, promoted.Current);

        // Save the abandoned state, then accept and settle a follow-up delivery.
        if (rewrite) Assert.Equal(Gate.Allowed, Recovery.AutoSave(point, promoted, terms));
        var second = Ledger.Accept("etap2-tam", 0m);
        var nextFlow = new DeliveryFlow(second, "etap2-tam");
        point.tripId = second.ToString("N");
        point.roadId = "etap2-tam";
        terms.definition = "etap2-tam";
        terms.grosz = 25100;
        Assert.Equal(Gate.Allowed, Recovery.AutoSave(point, nextFlow, terms));
        Assert.Equal(Payment.Paid, Ledger.ConfirmUnload(second, 251m));
        Assert.Equal(251m, Ledger.Read().Balance);
    }

    [Fact]
    public void LegacyV1AndV2LedgersLoadAndUpgradeOnlyOnAbandon()
    {
        var id = Guid.NewGuid();
        using (var w = new BinaryWriter(File.Create(LedgerPath)))
        {
            w.Write(1); w.Write(20m); w.Write(1); w.Write(id.ToByteArray()); w.Write("legacy"); w.Write(false);
        }
        Assert.Equal(20m, Ledger.Read().Balance);
        Assert.Equal(Payment.Abandoned, Ledger.Abandon(id));
        var snap = Ledger.Read();
        Assert.Equal(20m, snap.Balance);
        Assert.True(Assert.Single(snap.Deliveries).IsAbandoned);
    }

    [Theory]
    [InlineData(DeliveryFlow.Stage.AwaitingCoupling)]
    [InlineData(DeliveryFlow.Stage.Driving)]
    [InlineData(DeliveryFlow.Stage.AtDock)]
    public void DeliveryFlowTransitionsToAbandonedAndStops(DeliveryFlow.Stage initial)
    {
        var id = Guid.NewGuid();
        var flow = new DeliveryFlow(id, "job");
        long seq = 0;
        if (initial != DeliveryFlow.Stage.AwaitingCoupling)
            Assert.True(flow.TryApply(id, seq++, DeliveryFlow.Event.Coupled));
        if (initial == DeliveryFlow.Stage.AtDock)
            Assert.True(flow.TryApply(id, seq++, DeliveryFlow.Event.DockReached));
        Assert.True(flow.TryApply(id, seq++, DeliveryFlow.Event.Abandoned));
        Assert.Equal(DeliveryFlow.Stage.Abandoned, flow.Current);
        Assert.False(flow.TryApply(id, seq++, DeliveryFlow.Event.Coupled));
        Assert.False(flow.TryApply(id, seq++, DeliveryFlow.Event.DockReached));
        Assert.False(flow.TryApply(id, seq++, DeliveryFlow.Event.UnloadConfirmed));
        Assert.False(flow.TryApply(id, seq++, DeliveryFlow.Event.Abandoned));
    }

    [Fact]
    public void Version2LedgerRejectsAbandonedByte()
    {
        var id = Ledger.Accept("job", 0m);
        var data = File.ReadAllBytes(LedgerPath);
        // Flip the final paid flag byte (right before the 4-byte CRC) to 2 and recompute CRC.
        data[^5] = 2;
        uint crc = uint.MaxValue;
        for (int i = 0; i < data.Length - 4; i++)
        {
            crc ^= data[i];
            for (int bit = 0; bit < 8; bit++)
                crc = (crc >> 1) ^ ((crc & 1) == 0 ? 0u : 0xedb88320u);
        }
        BitConverter.GetBytes(~crc).CopyTo(data, data.Length - 4);
        File.WriteAllBytes(LedgerPath, data);
        if (File.Exists(LedgerPath + ".bak")) File.Delete(LedgerPath + ".bak");
        Assert.Throws<InvalidDataException>(() => Ledger.Read());
    }
}
