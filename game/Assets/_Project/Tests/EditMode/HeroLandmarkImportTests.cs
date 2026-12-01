using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Game.World;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Game.Tests
{
    public class HeroLandmarkImportTests
    {
        [Test]
        public void ImportedHeroLandmarksKeepTheirLodAndShadowPolicies()
        {
            var expected = new Dictionary<string, float[]>
            {
                ["landmark_radule_church"] = new[] { 70f, 20000f },
                ["landmark_grajewo_church"] = new[] { 70f, 280f, 20000f },
                ["landmark_grajewo_belfry"] = new[] { 55f, 450f },
                ["landmark_grajewo_square"] = new[] { 45f, 160f },
                ["landmark_korycin_church"] = new[] { 95f, 320f, 20000f },
                ["landmark_korycin_belfry"] = new[] { 60f, 220f, 450f },
                ["landmark_goniadz_church"] = new[] { 65f, 240f, 20000f },
                ["landmark_suchowola_church"] = new[] { 85f, 300f, 20000f },
                ["landmark_suchowola_papal_arch"] = new[] { 85f, 300f, 20000f },
                ["landmark_suprasl_church"] = new[] { 95f, 310f, 20000f },
                ["landmark_suprasl_gate"] = new[] { 95f, 310f, 20000f },
                ["landmark_suprasl_north"] = new[] { 95f, 310f, 20000f },
                ["landmark_suprasl_palace"] = new[] { 95f, 310f, 20000f },
                ["landmark_suprasl_sw"] = new[] { 95f, 310f, 20000f },
                ["landmark_suprasl_theologian"] = new[] { 95f, 310f, 20000f },
                ["landmark_suprasl_west"] = new[] { 95f, 310f, 20000f },
            };
            string name = "HeroLandmarkImportTest-" + Guid.NewGuid().ToString("N");
            string folder = "Assets/" + name;
            string input = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Library", name + ".json"));
            string rows = string.Join(",", expected.Keys.Select(proto => $"{{\"p\":\"{proto}\",\"e\":20,\"n\":30,\"z\":130,\"yaw\":0}}"));
            Assert.That(AssetDatabase.CreateFolder("Assets", name), Is.Not.Empty);
            try
            {
                AssetDatabase.CreateFolder(folder, "Materials");
                AssetDatabase.CreateFolder(folder, "Textures");
                File.WriteAllText(input, $"{{\"instances\":[{rows}]}}");
                var importer = Type.GetType("Game.World.Import.InstanceImporter, Game.World.Import.Editor", true);
                var resultType = Type.GetType("Game.World.Import.RegionImporter+Result, Game.World.Import.Editor", true);
                var chunkType = Type.GetType("Game.World.Import.RegionImporter+Chunk, Game.World.Import.Editor", true);
                var result = Activator.CreateInstance(resultType);
                resultType.GetField("Region").SetValue(result, name);
                resultType.GetField("Dir").SetValue(result, folder);
                ((IList)resultType.GetField("Chunks").GetValue(result)).Add(Activator.CreateInstance(chunkType));
                var set = (WorldInstanceSet)importer.GetMethod("Build").Invoke(null, new object[] { result, new List<string> { input }, null });
                Assert.That(set.Count, Is.EqualTo(expected.Count));
                CollectionAssert.AreEquivalent(expected.Keys, set.prototypes.Select(proto => proto.name));
                foreach (var proto in set.prototypes)
                {
                    Assert.That(proto.count, Is.EqualTo(1), proto.name);
                    Assert.That(proto.lods, Has.Length.EqualTo(expected[proto.name].Length), proto.name);
                    CollectionAssert.AreEqual(expected[proto.name], proto.lodEndM, proto.name);
                    int shadowMask = proto.name.StartsWith("landmark_suchowola_", StringComparison.Ordinal) ? 0b001 : 0b011;
                    Assert.That(proto.shadowLodMask, Is.EqualTo(shadowMask), proto.name);
                }
            }
            finally
            {
                File.Delete(input);
                AssetDatabase.DeleteAsset(folder);
            }
        }
    }
}
