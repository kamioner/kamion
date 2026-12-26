using System;
using System.IO;
using Game.Core;
using Game.Gameplay;
using Game.UI;
using Game.UI.Skins.MainMenu;
using Xunit;

[CollectionDefinition("Menu files", DisableParallelization = true)]
public sealed class MenuFilesCollection { }

[Collection("Menu files")]
public sealed class CompanyMenuTests : IDisposable
{
    // GameDataPath caches its first resolution. Use only a directory owned by this test class.
    static readonly string Root = Directory.CreateTempSubdirectory("kamion-menu-").FullName;

    public CompanyMenuTests()
    {
        Directory.CreateDirectory(Root);
        var previous = Environment.GetEnvironmentVariable("KAMION_DATA_DIR");
        try
        {
            Environment.SetEnvironmentVariable("KAMION_DATA_DIR", Root);
            Assert.Equal(Root, GameDataPath.Root);
        }
        finally { Environment.SetEnvironmentVariable("KAMION_DATA_DIR", previous); }
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (!Directory.Exists(Path.Combine(dir.FullName, "game", "Assets"))) dir = dir.Parent;
        File.Copy(Path.Combine(dir.FullName, "game/Assets/_Project/Gameplay/Resources/EconomySettings.json"),
            Path.Combine(Root, "EconomySettings.json"));
    }

    public void Dispose() => Directory.Delete(Root, true);

    static MainMenuModel Menu() => new MainMenuSession(
        new[] { new BootRegionChoice { Id = "dw678-06", Available = true } },
        new StartMenuOptions(), _ => { }, () => { }).Build(null, null, null, () => { });

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void DamagedInactiveProfileCannotBlockCurrentBalance(bool interruptedCreation)
    {
        var active = CompanyFiles.Create(Root, "Pierwsza");
        var store = new CompanyProfile.Store();
        store.ConfirmUnload(store.Accept("etap2-powrot", 0), 246m);
        var other = Path.Combine(CompanyFiles.Root(Root), Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(other);
        File.WriteAllText(Path.Combine(other, "name.txt"), interruptedCreation ? "" : "Druga");
        if (!interruptedCreation)
        {
            new DeliveryLedger(Path.Combine(other, "deliveries.bin")).Accept("etap2-tam", 0);
            File.WriteAllBytes(Path.Combine(other, "fuel.bin"), new byte[1]);
        }
        var menu = Menu();
        Assert.False(menu.ReadFailed);
        Assert.NotEmpty(menu.Notice);
        Assert.Equal(246m, menu.Save.Balance);
        Assert.Equal(active.ToString("N"), Assert.Single(menu.Companies).Id);
        Assert.True(File.Exists(Path.Combine(other, "name.txt")));
    }

    [Fact]
    public void CrashBeforeFirstCheckpointOffersFirstCourseAgain()
    {
        var id = CompanyFiles.Create(Root, "Pierwsza");
        var store = new CompanyProfile.Store();
        var offers = new OfferAcceptance(store, 0);
        offers.Begin("box");
        Assert.True(offers.TryConfirm("etap2-powrot", "box", "Cargo24t"));
        // Process stops before DeliveryResumeAdapter.Save. No driving scene runs before Build.
        var menu = Menu();
        Assert.False(menu.ReadFailed);
        Assert.Equal(MenuCommand.FirstCourse, menu.First);
        Assert.True(Assert.Single(store.Active.ReadDeliveries().Deliveries).IsAbandoned);
        Assert.Equal(0m, store.Active.Balance);
        Assert.Equal(id, new CompanyProfile.Store().Active.Id);
        Assert.Equal(MenuCommand.FirstCourse, Menu().First);
    }

    [Fact]
    public void FirstCheckpointKeepsTheDeliveryAndItsPrice()
    {
        var id = CompanyFiles.Create(Root, "Pierwsza");
        var profile = new CompanyProfile.Store().Active;
        var store = new CompanyProfile.Store();
        var offers = new OfferAcceptance(store, 0);
        offers.Begin("box");
        Assert.True(offers.TryConfirm("etap2-powrot", "box", "Cargo24t"));
        var flow = offers.Active;
        var terms = new DeliveryRecovery.Binding { profile = id.ToString("N"), tractor = "truck",
            trailer = "box", definition = flow.DefinitionId, preset = "Cargo24t", grosz = 24600 };
        Assert.Equal(SaveVersionGate.Result.Allowed, profile.Recovery.AutoSave(
            new DriveCheckpoint { version = 1, regionId = "dw678-06", roadId = flow.DefinitionId, nextRegionId = "",
                tripId = flow.DeliveryId.ToString("N") }, flow, terms));
        var menu = Menu();
        Assert.False(menu.ReadFailed);
        Assert.Equal(MenuCommand.Continue, menu.First);
        Assert.Equal("Magazyn", menu.Save.Destination);
        Assert.Equal(SaveVersionGate.Result.Allowed, profile.Recovery.Inspect(id, out _, out var current, out var saved));
        Assert.Equal(flow.DeliveryId, current.DeliveryId);
        Assert.Equal(24600, saved.grosz);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void DetourCanResumeFromAnInstalledTransitTile(bool installed)
    {
        const string detour = "bialystok-wygoda";
        var id = CompanyFiles.Create(Root, "Pierwsza");
        var profile = new CompanyProfile.Store().Active;
        var job = profile.Ledger.Accept("etap2-powrot", 0);
        var flow = new DeliveryFlow(job, "etap2-powrot");
        flow.TryApply(job, 0, DeliveryFlow.Event.Coupled);
        var terms = new DeliveryRecovery.Binding { profile = id.ToString("N"), tractor = "truck",
            trailer = "box", definition = flow.DefinitionId, preset = "Cargo24t", grosz = 24600, offRoute = true };
        Assert.Equal(SaveVersionGate.Result.Allowed, profile.Recovery.AutoSave(
            new DriveCheckpoint { version = 1, regionId = detour, roadId = flow.DefinitionId,
                tripId = job.ToString("N"), nextRegionId = "" }, flow, terms));
        string scene = null;
        var menu = new MainMenuSession(new[] {
            new BootRegionChoice { Id = "dw678-06", Available = true },
            new BootRegionChoice { Id = detour, NoStart = installed }
        }, new StartMenuOptions(), region => scene = region, () => { }).Build(null, null, null, () => { });
        Assert.Equal(installed, menu.Enabled(MenuCommand.Continue));
        menu.Run(MenuCommand.Continue);
        Assert.Equal(installed ? "dw678-06" : null, scene);
        Assert.Equal(SaveVersionGate.Result.Allowed, profile.Recovery.Inspect(id, out var saved, out _, out _));
        Assert.Equal(detour, saved.regionId);
    }

    [Fact]
    public void BrokenActiveBalanceStillRequiresRetry()
    {
        CompanyFiles.Create(Root, "Pierwsza");
        var store = new CompanyProfile.Store();
        store.ConfirmUnload(store.Accept("etap2-powrot", 0), 246m);
        File.WriteAllBytes(Path.Combine(store.Active.DirectoryPath, "fuel.bin"), new byte[1]);
        Assert.True(Menu().ReadFailed);
    }
}
