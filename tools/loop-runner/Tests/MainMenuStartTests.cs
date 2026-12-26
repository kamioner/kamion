using System;
using System.Collections.Generic;
using System.IO;
using Game.Gameplay;
using Xunit;

namespace LoopRunner.Tests
{
    public sealed class MainMenuStartTests : IDisposable
    {
        readonly string root = Path.Combine(Path.GetTempPath(), "KamionMenu", Guid.NewGuid().ToString("N"));
        public MainMenuStartTests() => Directory.CreateDirectory(root);
        public void Dispose() => Directory.Delete(root, true);
        string Selected => File.ReadAllText(Path.Combine(CompanyFiles.Root(root), CompanyFiles.SelectionFile));

        [Fact]
        public void MenuReadsEachLegacyHistoryOnceAndRefreshesOnReturn()
        {
            var settingsPath = Path.Combine(root, "EconomySettings.json");
            File.WriteAllText(settingsPath, @"{""currency"":""PLN"",""fuelPricePerLitre"":""6.50"",
                ""paidDeliveriesForNewOffers"":3,""companiesPerProfile"":1,""reportSimulationHour"":0}");
            var store = new CompanyProfile.Store(root, EconomySettings.Load(settingsPath));
            store.Create("Nowa");
            var active = store.Create("Trasy");
            const int count = 2048;
            using (var file = new BinaryWriter(File.Create(Path.Combine(active.DirectoryPath, "deliveries.bin"))))
            {
                file.Write(1); file.Write(10m); file.Write(count);
                for (int i = 0; i < count; i++)
                {
                    file.Write(Guid.NewGuid().ToByteArray()); file.Write("etap2-tam");
                    file.Write((byte)1); file.Write(150m);
                }
            }
            Assert.Single(store.StartedCompanies());
            long start = GC.GetAllocatedBytesForCurrentThread();
            decimal balance = active.Balance;
            long single = GC.GetAllocatedBytesForCurrentThread() - start;
            start = GC.GetAllocatedBytesForCurrentThread();
            var row = Assert.Single(store.StartedCompanies());
            long menu = GC.GetAllocatedBytesForCurrentThread() - start;
            Assert.Equal(active.Id, row.Profile.Id);
            Assert.Equal(10m + count * 150m, row.Balance);
            Assert.Equal(balance, row.Balance);
            Assert.True(menu < single * 1.5, $"Menu {menu}, single read {single}");
            var trip = active.Ledger.Accept("etap2-powrot", 0m);
            active.Ledger.ConfirmUnload(trip, 120m);
            Assert.Equal(balance + 120m, Assert.Single(store.StartedCompanies()).Balance);
        }

        [Fact]
        public void NewCompanyIsSelectedAndTheOldOneStays()
        {
            var first = CompanyFiles.Create(root, " Trans Biebrza ");
            string folder = Path.Combine(CompanyFiles.Root(root), first.ToString("N"));
            Assert.Equal("Trans Biebrza", File.ReadAllText(Path.Combine(folder, CompanyFiles.NameFile)));
            File.WriteAllText(Path.Combine(folder, "delivery.json"), "open delivery");
            var second = CompanyFiles.Create(root, "Druga");
            Assert.Equal(second.ToString("N"), Selected);
            Assert.Equal("open delivery", File.ReadAllText(Path.Combine(folder, "delivery.json")));
            CompanyFiles.Select(root, first);
            Assert.Equal(first.ToString("N"), Selected);
            Assert.Single(Directory.GetFiles(CompanyFiles.Root(root)));
        }

        [Fact]
        public void UnknownCompanyDoesNotReplaceTheSelection()
        {
            var id = CompanyFiles.Create(root, "Firma");
            Assert.Throws<KeyNotFoundException>(() => CompanyFiles.Select(root, Guid.NewGuid()));
            Assert.Throws<ArgumentException>(() => CompanyFiles.Create(root, " "));
            Assert.Equal(id.ToString("N"), Selected);
        }

        [Fact]
        public void OldSingleCompanySaveIsRecognised()
        {
            Assert.False(CompanyFiles.NeedsMigration(root));
            File.WriteAllText(Path.Combine(root, "deliveries.bin"), "");
            Assert.True(CompanyFiles.NeedsMigration(root));
            CompanyFiles.Create(root, "Firma");
            Assert.False(CompanyFiles.NeedsMigration(root));
        }

        [Fact]
        public void ResumeLoadsTheSavedTileOrItsNeighbour()
        {
            var route = new[] { "a", "b", "corner", "d", "e" };
            var build = new HashSet<string>(route);
            Func<string, bool> start = id => build.Contains(id) && id != "corner";
            Assert.Equal("d", StartPlace.Resume("d", route, build.Contains, start));
            Assert.Equal("b", StartPlace.Resume("corner", route, build.Contains, start));
            Assert.Null(StartPlace.Resume("gone", route, build.Contains, start));
            Assert.Null(StartPlace.Resume("corner", null, build.Contains, start));
            Assert.Null(StartPlace.Resume(null, route, build.Contains, start));
            Assert.Equal("a", StartPlace.First(new[] { null, "", "corner", "a", "b" }, start));
            Assert.Null(StartPlace.First(new[] { "gone" }, start));
        }
    }
}
