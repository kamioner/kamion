using System;
using System.IO;
using System.Text;
using Game.UI.CabDisplays;
using NUnit.Framework;
using UnityEngine;
using Source = Game.UI.CabDisplays.NavMapData.Source;

namespace Game.Tests
{
    public class NavMapSourceTests
    {
        private static byte[] MapBytes(ushort version, Source roadSource = Source.Mixed)
        {
            using var stream = new MemoryStream();
            using var writer = new BinaryWriter(stream, Encoding.UTF8);
            writer.Write(Encoding.ASCII.GetBytes("KNAV"));
            writer.Write(version);
            writer.Write(0f);
            writer.Write(0f);
            writer.Write(20f);
            writer.Write(20f);
            writer.Write((ushort)2); // names
            writer.Write((ushort)0);
            byte[] name = Encoding.UTF8.GetBytes("Łąkowa");
            writer.Write((ushort)name.Length);
            writer.Write(name);

            writer.Write((ushort)1); // road
            if (version == 2) writer.Write((byte)roadSource);
            writer.Write((byte)1);
            writer.Write((byte)0);
            writer.Write(9f);
            writer.Write((ushort)1); // name
            writer.Write((ushort)2); // points
            writer.Write(0f);
            writer.Write(0f);
            writer.Write(20f);
            writer.Write(20f);

            writer.Write((ushort)1); // building
            if (version == 2) writer.Write((byte)Source.Bdot);
            writer.Write((ushort)3);
            writer.Write(1f);
            writer.Write(1f);
            writer.Write(20f);
            writer.Write(1f);
            writer.Write(20f);
            writer.Write(20f);
            writer.Write((ushort)1); // triangle
            writer.Write((ushort)0);
            writer.Write((ushort)1);
            writer.Write((ushort)2);

            if (version == 2) writer.Write((byte)Source.Mixed);
            writer.Write(1u); // route points
            writer.Write(20f);
            writer.Write(20f);
            writer.Write((ushort)1);
            writer.Write((ushort)50);
            return stream.ToArray();
        }

        [TestCase(1, Source.Unknown, Source.Unknown, Source.Unknown)]
        [TestCase(2, Source.Mixed, Source.Bdot, Source.Mixed)]
        public void ReadsGeometryAndSources(int version, Source road, Source building, Source route)
        {
            var map = NavMapData.Parse(MapBytes((ushort)version));
            Assert.That(map.RoadSource, Is.EqualTo(new[] { road }));
            Assert.That(map.BuildingSource, Is.EqualTo(new[] { building }));
            Assert.That(map.RouteSource, Is.EqualTo(route));
            Assert.That(map.Names[map.RoadName[0]], Is.EqualTo("Łąkowa"));
            Assert.That(map.RoadWidth[0], Is.EqualTo(9f));
            Assert.That(map.RoadPoints[1], Is.EqualTo(new Vector2(20f, 20f)));
            Assert.That(map.BuildingTris, Is.EqualTo(new[] { 0, 1, 2 }));
            Assert.That(map.Route[0], Is.EqualTo(new Vector2(20f, 20f)));
            Assert.That(map.RouteLimit[0], Is.EqualTo(50));

            var shifted = map.Shifted(Vector2.one);
            Assert.That(shifted.BuildingPoints[0], Is.EqualTo(new Vector2(2f, 2f)));
            Assert.That(shifted.RoadSource[0], Is.EqualTo(road));
            Assert.That(shifted.BuildingSource[0], Is.EqualTo(building));
            Assert.That(shifted.RouteSource, Is.EqualTo(route));
        }

        [Test]
        public void RejectsUnknownSourceAndFutureVersion()
        {
            Assert.Throws<FormatException>(() => NavMapData.Parse(MapBytes(2, Source.Unknown)));
            Assert.Throws<FormatException>(() => NavMapData.Parse(MapBytes(3)));
        }
    }
}
