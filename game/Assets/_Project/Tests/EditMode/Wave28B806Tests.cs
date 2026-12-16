using System;
using System.Collections.Generic;
using System.IO;
using Game.Core;
using Game.World.Streaming;
using NUnit.Framework;
using UnityEngine;
using Part = Game.Core.SaveCohort.Part;

namespace Game.Tests
{
    public sealed class Wave28B806Tests
    {
        // WORKING_VALUE: synthetic route, generations and reservation sizes.
        static readonly string[] Route = { "Białystok", "S8", "Tykocin", "Białystok", "DK65" };
        string directory;

        [SetUp]
        public void Start() => directory = Directory.CreateDirectory(
            Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"))).FullName;

        [TearDown]
        public void Clean() => Directory.Delete(directory, true);

        static DriveCheckpoint Capture(int index)
        {
            var cursor = new LapCursor(Route);
            for (int i = 0; i <= index; i++) Assert.IsTrue(cursor.TryEnter(Route[i]));
            return new DriveCheckpoint
            {
                version = 1, regionId = Route[index], roadId = "ring", tripId = "loop",
                visitNumber = cursor.VisitIndex + 1, nextRegionId = cursor.NextTileId
            };
        }

        void Write(int generation, int index, int parts)
        {
            var drive = Capture(index);
            var loads = new LoadCommitments(64);
            Assert.IsTrue(loads.TryReserve(drive.nextRegionId, "pending-only", 32, out var pending));
            Assert.AreEqual(32, loads.ReservedBytes);
            var json = drive.ToJson();
            StringAssert.DoesNotContain("pending-only", json);
            File.WriteAllText(Path.Combine(directory, generation + ".Drive"), json);
            if (parts == 1) throw new IOException("Interrupted after Drive");
            File.WriteAllText(Path.Combine(directory, generation + ".Tractor"), "vehicle" + generation);
            if (parts == 2) throw new IOException("Interrupted after Tractor");
            File.WriteAllText(Path.Combine(directory, generation + ".Ledger"), "ledger" + generation);
        }

        IEnumerable<SaveCohort.Header> Scan()
        {
            foreach (var file in Directory.GetFiles(directory))
                yield return new SaveCohort.Header("A", long.Parse(Path.GetFileNameWithoutExtension(file)),
                    (Part)Enum.Parse(typeof(Part), Path.GetExtension(file).Substring(1)), file);
        }

        [TestCase(1, 1, 0)]
        [TestCase(2, 1, 0)]
        [TestCase(3, 2, 3)]
        public void RestartDuringNeighbourRead(int parts, int expectedGeneration, int expectedIndex)
        {
            Write(1, 0, 3);
            if (parts < 3) Assert.Throws<IOException>(() => Write(2, 3, parts));
            else Write(2, 3, parts);

            Assert.IsTrue(SaveCohort.TryRead("A", Scan(), h => File.ReadAllText(h.RevisionId),
                out var drive, out var tractor, out var ledger));
            Assert.AreEqual("vehicle" + expectedGeneration, tractor);
            Assert.AreEqual("ledger" + expectedGeneration, ledger);
            Assert.IsTrue(drive.TryRestoreVisit(Route, out var index, out var next));
            Assert.AreEqual(expectedIndex, index);
            Assert.AreEqual(Route[expectedIndex + 1], next);
            var restarted = new LoadCommitments(64);
            Assert.IsTrue(restarted.TryReserve(next, "pending-only", 64, out _));
            TestContext.WriteLine($"parts={parts}, generation={expectedGeneration}, index={index}, {drive.regionId} -> {next}");
        }

        [Test]
        public void SamePoseWithoutVisitDoesNotChooseAnExit()
        {
            var current = Capture(3);
            var old = JsonUtility.ToJson(new LegacyDrive(current));
            Assert.IsTrue(DriveCheckpoint.TryFromJson(old, out var before));
            Assert.IsTrue(before.TryRestore(default, out _, out _));
            Assert.IsFalse(before.TryRestoreVisit(Route, out var index, out var exit));
            Assert.AreEqual(-1, index);
            Assert.IsNull(exit);
            Assert.IsTrue(DriveCheckpoint.TryFromJson(current.ToJson(), out var after));
            Assert.IsTrue(after.TryRestoreVisit(Route, out index, out exit));
            Assert.AreEqual(3, index);
            Assert.AreEqual("DK65", exit);
            var changed = (string[])Route.Clone();
            changed[4] = "S8";
            Assert.IsFalse(after.TryRestoreVisit(changed, out _, out _));
            Assert.IsFalse(DriveCheckpoint.TryFromJson(current.ToJson().Replace("visitNumber", "lost"), out _));
            Assert.IsFalse(DriveCheckpoint.TryFromJson(current.ToJson().Replace("nextRegionId", "lost"), out _));
        }

        [Serializable]
        sealed class LegacyDrive
        {
            public int version, lane;
            public string regionId, roadId, tripId;
            public DriveCheckpoint.Member tractor, trailer;

            public LegacyDrive(DriveCheckpoint source)
            {
                version = source.version;
                lane = source.lane;
                regionId = source.regionId;
                roadId = source.roadId;
                tripId = source.tripId;
                tractor = source.tractor;
                trailer = source.trailer;
            }
        }
    }
}
