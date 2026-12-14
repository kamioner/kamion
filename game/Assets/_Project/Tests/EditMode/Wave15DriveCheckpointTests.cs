using System;
using Game.Core;
using NUnit.Framework;
using UnityEngine;
using Origin = Game.Core.DriveCheckpoint.Origin;
using Member = Game.Core.DriveCheckpoint.Member;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: all identifiers, anchors, positions and angles are synthetic.
    public class Wave15DriveCheckpointTests
    {
        static DriveCheckpoint Sample()
        {
            var origin = new Origin(650000.125, 530000.25, 119.5);
            return new DriveCheckpoint
            {
                version = DriveCheckpoint.CurrentVersion, regionId = "test", roadId = "road", lane = -1,
                tripId = "b80ebd7d-6389-4dfb-a9f1-5d165afcb525",
                tractor = origin.Capture(new Vector3(1.015625f, 2, 3), 359),
                trailer = origin.Capture(new Vector3(1.03125f, 1, -8), 2)
            };
        }

        static void Same(Member expected, Member actual)
        {
            Assert.AreEqual(expected.east, actual.east);
            Assert.AreEqual(expected.north, actual.north);
            Assert.AreEqual(expected.height, actual.height);
            Assert.AreEqual(expected.yawDegrees, actual.yawDegrees);
        }

        [Test]
        public void JsonAndRebasePreserveGlobalRigAndSignedArticulation()
        {
            var before = Sample();
            Assert.AreEqual(650001.140625, before.tractor.east);
            Assert.AreEqual(530003.25, before.tractor.north);
            Assert.AreEqual(121.5, before.tractor.height);
            Assert.IsTrue(DriveCheckpoint.TryFromJson(before.ToJson(), out var after));
            Assert.AreEqual(before.version, after.version);
            Assert.AreEqual(before.regionId, after.regionId);
            Assert.AreEqual(before.roadId, after.roadId);
            Assert.AreEqual(before.lane, after.lane);
            Assert.AreEqual(before.tripId, after.tripId);
            var next = new Origin(652048.125, 528976.25, 124.5);
            Assert.IsTrue(after.TryRestore(next, out var a, out var b));
            Assert.AreEqual(new Vector3(-2046.984375f, -3, 1027), a);
            Assert.AreEqual(new Vector3(-2046.96875f, -4, 1016), b);
            Same(before.tractor, next.Capture(a, after.tractor.yawDegrees));
            Same(before.trailer, next.Capture(b, after.trailer.yawDegrees));
            Assert.AreEqual(3f, Mathf.DeltaAngle((float)after.tractor.yawDegrees, (float)after.trailer.yawDegrees));
        }

        [TestCase(double.NaN)]
        [TestCase(double.PositiveInfinity)]
        [TestCase(double.NegativeInfinity)]
        public void RejectsNonFiniteValues(double bad)
        {
            Assert.Throws<ArgumentException>(() => new Origin(0, bad, 0));
            Assert.Throws<ArgumentException>(() => default(Origin).Capture(new Vector3(0, (float)bad, 0), 0));
            var data = Sample();
            data.tractor.north = bad;
            Assert.Throws<InvalidOperationException>(() => data.ToJson());
            data = Sample();
            data.trailer.yawDegrees = bad;
            Assert.IsFalse(data.TryRestore(default, out _, out _));
        }

        [TestCase("regionId", "missing")]
        [TestCase("test", "   ")]
        [TestCase("east", "missing")]
        [TestCase("359", "NaN")]
        [TestCase("359", "Infinity")]
        [TestCase("359", "-Infinity")]
        [TestCase("359", "1e9999")]
        public void RejectsCorruptDocument(string token, string replacement)
        {
            var json = Sample().ToJson();
            StringAssert.Contains(token, json);
            Assert.IsFalse(DriveCheckpoint.TryFromJson(json.Replace(token, replacement), out var result));
            Assert.IsNull(result);
        }

        [Test]
        public void LocalOverflowRejectsBothMembers()
        {
            var data = Sample();
            data.trailer.height = double.MaxValue;
            Assert.IsFalse(data.TryRestore(default, out var a, out var b));
            Assert.AreEqual(Vector3.zero, a);
            Assert.AreEqual(Vector3.zero, b);
        }
    }
}
