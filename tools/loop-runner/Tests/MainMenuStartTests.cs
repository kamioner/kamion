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
