using System;
using System.IO;
using Game.Gameplay;
using Game.Core;
using Xunit;
using Gate = Game.Core.SaveVersionGate.Result;

public sealed class Petla07Tests : IDisposable
{
    readonly string dir = Directory.CreateTempSubdirectory().FullName;
    readonly Guid profile = Guid.NewGuid();
    DeliveryLedger Ledger => new(Path.Combine(dir, "deliveries.bin"));
    DeliveryRecovery Session => new(dir);
    public void Dispose() => Directory.Delete(dir, true);

    [Fact]
    public void AcceptWithoutCheckpointBlocksNewOffer()
    {
        Assert.Equal(Gate.Missing, Session.Inspect(profile, out _, out _, out _));
        Ledger.Accept("job", 0);
        Assert.Equal(Gate.Invalid, Session.Inspect(profile, out _, out _, out _));
        Assert.Single(Ledger.Read().Deliveries);
    }

    [Fact]
    public void StalePaidSessionCannotReplaceNewCheckpoint()
    {
        var terms = new DeliveryRecovery.Binding { profile = profile.ToString(), definition = "job",
            grosz = 123, tractor = "truck", trailer = "box", preset = "Cargo24t" };
        var first = Ledger.Accept("job", 0);
        var old = new DeliveryFlow(first, "job");
        var point = new DriveCheckpoint { version = 1, tripId = first.ToString(), roadId = "r", regionId = "a", nextRegionId = "" };
        Assert.Equal(Gate.Allowed, Session.AutoSave(point, old, terms));
        Ledger.ConfirmUnload(first, 1.23m);
        var next = Ledger.Accept("job", 0);
        Assert.Equal(Gate.Invalid, Session.Inspect(profile, out _, out _, out _));
        point.tripId = next.ToString();
        Assert.Equal(Gate.Allowed, Session.AutoSave(point, new DeliveryFlow(next, "job"), terms));
        point.tripId = first.ToString();
        Assert.Equal(Gate.Invalid, Session.AutoSave(point, old, terms));
        Assert.Equal(Gate.Allowed, Session.Inspect(profile, out _, out var current, out _));
        Assert.Equal(next, current.DeliveryId);
        Assert.Equal(DeliveryFlow.Stage.AwaitingCoupling, current.Current);
    }

    [Fact]
    public void ReturnHintsBelongToOneDeliveryAndOldBindingsStartEmpty()
    {
        const string trip = "etap2-powrot";
        var terms = UnityEngine.JsonUtility.FromJson<DeliveryRecovery.Binding>(
            "{\"profile\":\"" + profile + "\",\"definition\":\"etap2-powrot\",\"leg\":5,\"grosz\":24600," +
            "\"tractor\":\"truck\",\"trailer\":\"box\",\"preset\":\"Cargo24t\",\"offRoute\":false}");
        Assert.True(terms.Valid);
        Assert.Equal(0, terms.landmarksSeen);
        var id = Ledger.Accept(trip, 0);
        var flow = new DeliveryFlow(id, trip);
        flow.TryApply(id, 0, DeliveryFlow.Event.Coupled);
        var point = new DriveCheckpoint { version = 1, tripId = id.ToString(), roadId = trip,
            regionId = "dw678-01", nextRegionId = "" };
        terms.landmarksSeen = 3;
        Assert.Equal(Gate.Allowed, Session.AutoSave(point, flow, terms));
        Assert.Equal(Gate.Allowed, Session.Inspect(profile, out _, out _, out var restored));
        Assert.Equal(3, restored.landmarksSeen);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void RestartAndPaymentBeforeSave(bool dock)
    {
        var id = Ledger.Accept("job", 0);
        var flow = new DeliveryFlow(id, "job");
        var point = new DriveCheckpoint { version = 1, tripId = id.ToString(), roadId = "r", regionId = "b", nextRegionId = "" };
        var terms = new DeliveryRecovery.Binding { profile = profile.ToString(), definition = "job",
            grosz = 123, leg = 1, tractor = "truck", trailer = "box", preset = "Cargo24t" };
        Assert.Equal(Gate.Allowed, Session.AutoSave(point, flow, terms));
        flow.TryApply(id, 0, DeliveryFlow.Event.Coupled);
        if (dock) flow.TryApply(id, 1, DeliveryFlow.Event.DockReached);
        Assert.Equal(Gate.Allowed, Session.AutoSave(point, flow, terms));
        Assert.Equal(Gate.Invalid, Session.Inspect(Guid.NewGuid(), out _, out _, out _));
        Assert.Equal(Gate.Allowed, Session.Inspect(profile, out _, out var loaded, out var binding));
        Assert.Equal(flow.Current, loaded.Current);
        Assert.Equal(id, loaded.DeliveryId);
        Assert.Equal(1, binding.leg);
        Assert.Equal(123, binding.grosz);
        Ledger.ConfirmUnload(id, 1.23m);
        Assert.Equal(Gate.Allowed, Session.Inspect(profile, out _, out var done, out _));
        Assert.Equal(DeliveryFlow.Stage.Unloaded, done.Current);
        Assert.Equal(1.23m, Ledger.Read().Balance);
        string file = Path.Combine(dir, DeliveryRecovery.FileName);
        string original = File.ReadAllText(file);
        Assert.True(File.Exists(file + ".bak"));
        File.Delete(file + ".bak"); // Without a usable copy, never overwrite damaged data.
        foreach (string bad in new[] { original.Replace("Cargo24t", "Gross40t"),
            original.Insert(1, "\"version\":1,"), original.Replace("\"version\":1", "\"version\":2") })
        {
            File.WriteAllText(file, bad);
            Assert.NotEqual(Gate.Allowed, Session.Inspect(profile, out _, out _, out _));
            Assert.NotEqual(Gate.Allowed, Session.AutoSave(point, flow, terms));
            Assert.Equal(bad, File.ReadAllText(file));
        }
    }
}
