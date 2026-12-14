using System;
using System.IO;
using Game.Core;
using NUnit.Framework;
using Stage = Game.Core.RouteBookmarkStore.SaveStage;

namespace Game.Tests.EditMode
{
    public class Wave19PlanRecoveryTests
    {
        // WORKING_VALUE: synthetic profile IDs, ordered stops and visit indices.
        readonly string[] oldStops = { "A", "B", "A" };
        readonly string[] newStops = { "C", "C", "D" };
        string root, profile, other;

        [SetUp]
        public void SetUp()
        {
            root = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
            profile = Directory.CreateDirectory(Path.Combine(root, "alpha")).FullName;
            other = Directory.CreateDirectory(Path.Combine(root, "beta")).FullName;
            RouteBookmark.Save(other, new[] { "beta-only" }, 0);
        }

        [TearDown]
        public void TearDown() => Directory.Delete(root, true);

        static void Check(string directory, string[] ids, int index)
        {
            Assert.True(RouteBookmark.TryLoad(directory, out var saved), directory);
            CollectionAssert.AreEqual(ids, saved.StopIds, directory);
            Assert.AreEqual(index, saved.VisitIndex, directory);
        }

        [TestCase(true, Stage.Prepared)]
        [TestCase(true, Stage.Published)]
        [TestCase(false, Stage.Prepared)]
        [TestCase(false, Stage.Published)]
        public void RestartReadsOnlyCommittedVisits(bool previous, Stage failure)
        {
            if (previous) RouteBookmark.Save(profile, oldStops, 2);
            var crash = new IOException("Interrupted save");
            var thrown = Assert.Throws<IOException>(() =>
                RouteBookmarkStore.Save(profile, newStops, 1, stage =>
                {
                    if (stage == Stage.Prepared)
                        Check(Directory.GetDirectories(profile, ".route-*")[0], newStops, 1);
                    if (stage == failure) throw crash;
                }));
            Assert.AreSame(crash, thrown);
            if (failure == Stage.Published) Check(profile, newStops, 1);
            else if (previous) Check(profile, oldStops, 2);
            else Assert.False(RouteBookmark.TryLoad(profile, out _));
            Check(other, new[] { "beta-only" }, 0);
            Assert.IsEmpty(Directory.GetDirectories(profile));
        }

        [Test]
        public void OrphansNeverBecomePartOfNextPlan()
        {
            var orphan = Directory.CreateDirectory(Path.Combine(root, "alpha", ".route-" +
                Guid.NewGuid().ToString("N"))).FullName;
            RouteBookmark.Save(orphan, oldStops, 2);
            File.WriteAllText(Path.Combine(profile, RouteBookmark.FileName + ".tmp"), "{");
            Assert.False(RouteBookmark.TryLoad(profile, out _));
            RouteBookmarkStore.Save(profile, newStops, 1);
            Check(profile, newStops, 1);
            Check(orphan, oldStops, 2);
        }

        [Test]
        public void VersionOneSurvivesFailedReplacement()
        {
            var path = Path.Combine(profile, RouteBookmark.FileName);
            const string legacy = "{\"version\":1,\"stopIds\":[\"A\",\"B\",\"A\"],\"visitIndex\":2}";
            File.WriteAllText(path, legacy);
            Check(profile, oldStops, 2);
            Assert.Throws<FileNotFoundException>(() =>
                RouteBookmarkStore.Save(profile, newStops, 1, stage =>
                {
                    if (stage == Stage.Prepared)
                        File.Delete(Path.Combine(Directory.GetDirectories(profile)[0], RouteBookmark.FileName));
                }));
            Assert.AreEqual(legacy, File.ReadAllText(path));
            Check(profile, oldStops, 2);
            RouteBookmarkStore.Save(profile, newStops, 1);
            Check(profile, newStops, 1);
        }
    }
}
