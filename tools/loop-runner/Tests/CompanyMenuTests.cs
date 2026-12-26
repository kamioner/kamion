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
    public void BrokenActiveBalanceStillRequiresRetry()
    {
        CompanyFiles.Create(Root, "Pierwsza");
        var store = new CompanyProfile.Store();
        store.ConfirmUnload(store.Accept("etap2-powrot", 0), 246m);
        File.WriteAllBytes(Path.Combine(store.Active.DirectoryPath, "fuel.bin"), new byte[1]);
        Assert.True(Menu().ReadFailed);
    }
}
