using System;
using System.IO;
using System.Reflection;
using System.Text;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests
{
    public class NavMapSourceTests
    {
        // Game.Tests.EditMode has no assembly reference to Game.UI.
        private static readonly Type MapType = Type.GetType("Game.UI.CabDisplays.NavMapData, Game.UI", true);
        private static readonly MethodInfo Parse = MapType.GetMethod("Parse");
        private const byte Bdot = 2;
        private const byte Mixed = 3;

        private static T Field<T>(object map, string name) => (T)MapType.GetField(name).GetValue(map);

        private static byte[] MapBytes(ushort version, byte roadSource = Mixed)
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
            if (version == 2) writer.Write(roadSource);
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
            if (version == 2) writer.Write(Bdot);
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

            if (version == 2) writer.Write(Mixed);
            writer.Write(1u); // route points
            writer.Write(20f);
            writer.Write(20f);
            writer.Write((ushort)1);
            writer.Write((ushort)50);
            return stream.ToArray();
        }

        private static void AssertSources(object map, int road, int building, int route)
        {
            Assert.That(Convert.ToInt32(Field<Array>(map, "RoadSource").GetValue(0)), Is.EqualTo(road));
            Assert.That(Convert.ToInt32(Field<Array>(map, "BuildingSource").GetValue(0)), Is.EqualTo(building));
            Assert.That(Convert.ToInt32(Field<object>(map, "RouteSource")), Is.EqualTo(route));
        }

        [TestCase(1, 0, 0, 0)]
        [TestCase(2, 3, 2, 3)]
        public void ReadsGeometryAndSources(int version, int road, int building, int route)
        {
            object map = Parse.Invoke(null, new object[] { MapBytes((ushort)version) });
            AssertSources(map, road, building, route);
            Assert.That(Field<string[]>(map, "Names")[Field<ushort[]>(map, "RoadName")[0]], Is.EqualTo("Łąkowa"));
            Assert.That(Field<float[]>(map, "RoadWidth")[0], Is.EqualTo(9f));
            Assert.That(Field<Vector2[]>(map, "RoadPoints")[1], Is.EqualTo(new Vector2(20f, 20f)));
            Assert.That(Field<int[]>(map, "BuildingTris"), Is.EqualTo(new[] { 0, 1, 2 }));
            Assert.That(Field<Vector2[]>(map, "Route")[0], Is.EqualTo(new Vector2(20f, 20f)));
            Assert.That(Field<ushort[]>(map, "RouteLimit")[0], Is.EqualTo(50));

            object shifted = MapType.GetMethod("Shifted").Invoke(map, new object[] { Vector2.one });
            Assert.That(Field<Vector2[]>(shifted, "BuildingPoints")[0], Is.EqualTo(new Vector2(2f, 2f)));
            AssertSources(shifted, road, building, route);
        }

        [TestCase(2)]
        [TestCase(3)]
        public void RejectsUnknownSourceOrVersion(int version)
        {
            var error = Assert.Throws<TargetInvocationException>(
                () => Parse.Invoke(null, new object[] { MapBytes((ushort)version, 0) }));
            Assert.That(error.InnerException, Is.TypeOf<FormatException>());
        }
    }
}
