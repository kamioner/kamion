using System;
using System.IO;
using Game.Core;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    public class Wave18RouteBookmarkTests
    {
        // WORKING_VALUE: synthetic local IDs, visit indices and checkpoint.
        readonly string[] stops = { "A", "B", "A" };
        string profile;

        [SetUp]
        public void CreateProfile()
        {
            profile = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"))).FullName;
        }

        [TearDown]
        public void RemoveProfile() => Directory.Delete(profile, true);

        [Test]
        public void SecondOccurrenceSurvivesDiskRoundTrip()
        {
            Assert.IsFalse(RouteBookmark.TryLoad(profile, out _));
            RouteBookmark.Save(profile, stops, 2);
            Assert.IsTrue(RouteBookmark.TryLoad(profile, out var saved));
            CollectionAssert.AreEqual(stops, saved.StopIds);
            Assert.AreEqual(2, saved.VisitIndex);
            Assert.AreEqual("A", saved.StopIds[saved.VisitIndex]);
        }

        [Test]
        public void InvalidSavePreservesLastVisit()
        {
            RouteBookmark.Save(profile, stops, 2);
            Assert.Throws<ArgumentOutOfRangeException>(() => RouteBookmark.Save(profile, stops, stops.Length));
            Assert.IsTrue(RouteBookmark.TryLoad(profile, out var saved));
            Assert.AreEqual(2, saved.VisitIndex);
        }

        [TestCase("{")]
        [TestCase("{\"version\":1,\"stopIds\":[\"A\",\"B\",\"A\"],\"visitIndex\":3}")]
        [TestCase("{\"version\":1,\"stopIds\":[\"A\"],\"visitIndex\":-1}")]
        [TestCase("{\"version\":1,\"stopIds\":[\"A\"],\"visitIndex\":0.5}")]
        [TestCase("{\"version\":1,\"stopIds\":[\"A\"]}")]
        [TestCase("{\"version\":2,\"stopIds\":[\"A\"],\"visitIndex\":0}")]
        [TestCase("{\"version\":1,\"stopIds\":[\" \"],\"visitIndex\":0}")]
        public void BrokenPlanLeavesDriveCheckpointIntact(string broken)
        {
            var path = Path.Combine(profile, "drive-checkpoint.json");
            var drive = new DriveCheckpoint
            {
                version = DriveCheckpoint.CurrentVersion, regionId = "R", roadId = "D", tripId = "T"
            };
            File.WriteAllText(path, drive.ToJson());
            var before = File.ReadAllBytes(path);
            RouteBookmark.Save(profile, stops, 2);
            File.WriteAllText(Path.Combine(profile, RouteBookmark.FileName), broken);
            Assert.IsFalse(RouteBookmark.TryLoad(profile, out var saved));
            Assert.IsNull(saved);
            CollectionAssert.AreEqual(before, File.ReadAllBytes(path));
            Assert.IsTrue(DriveCheckpoint.TryFromJson(File.ReadAllText(path), out _));
        }
    }
}
