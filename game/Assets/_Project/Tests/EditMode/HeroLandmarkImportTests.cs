using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Game.World;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Game.Tests
{
    public class HeroLandmarkImportTests
    {
        [Test]
        public void ImportedHeroLandmarksKeepTheirLodAndShadowPolicies()
        {
            const string grajewoMaterial = "grajewo_plaster", supraslMaterial = "suprasl_lime";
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
            string root = "Assets/" + name;
            string folder = root + "/Region";
            string input = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Library", name + ".json"));
            string rows = string.Join(",", expected.Keys.Select(proto => $"{{\"p\":\"{proto}\",\"e\":20,\"n\":30,\"z\":130,\"yaw\":0}}"));
            var pbr = Type.GetType("Game.World.Import.WorldPbrMaterials, Game.World.Import.Editor", true);
            var resetPbr = pbr.GetMethod("Reset");
            string fixture = Path.Combine(Path.GetDirectoryName(input), name);
            Assert.That(AssetDatabase.CreateFolder("Assets", name), Is.Not.Empty);
            try
            {
                AssetDatabase.CreateFolder(root, "Region");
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
                var regionImporter = resultType.DeclaringType;
                var jsonType = Type.GetType("Game.World.Import.MiniJson, Game.World", true);
                string catalogPath = Path.Combine(Application.dataPath, "..", "..", "art-source", "world", "materials", "streetscape_materials.json");
                var parser = jsonType.GetMethod("Parse");
                Dictionary<string, object> ReadJson(string path) =>
                    (Dictionary<string, object>)parser.Invoke(null, new object[] { File.ReadAllText(path) });
                var catalog = ReadJson(catalogPath);
                var sets = (Dictionary<string, object>)ReadJson(Path.Combine(Path.GetDirectoryName(catalogPath), "materials_spec.json"))["sets"];
                // Generated texture packs are optional in a worktree. Supply tiny inputs while retaining
                // the shipped material definitions and the real import, mesh bake and shader selection.
                Directory.CreateDirectory(fixture);
                var tile = new Texture2D(4, 4, TextureFormat.RGBA32, false);
                tile.SetPixels(Enumerable.Repeat(Color.gray, 16).ToArray());
                tile.Apply();
                byte[] png = tile.EncodeToPNG();
                UnityEngine.Object.DestroyImmediate(tile);
                var fixtureSets = new Dictionary<string, object>
                {
                    ["plaster"] = FixtureSet("plaster", "T_plaster_BaseColor.png"),
                    ["parapet_runoff"] = FixtureSet("parapet_runoff", "T_parapet_runoff.png"),
                };
                resetPbr.Invoke(null, null);
                pbr.GetField("s_Spec", BindingFlags.Static | BindingFlags.NonPublic).SetValue(null, fixtureSets);

                Dictionary<string, object> FixtureSet(string key, string file)
                {
                    File.WriteAllBytes(Path.Combine(fixture, file), png);
                    var info = new Dictionary<string, object>
                    {
                        ["dir"] = fixture, ["files"] = new List<object> { file }, ["res"] = new List<object> { 4, 4 }
                    };
                    return new Dictionary<string, object>((Dictionary<string, object>)sets[key])
                    {
                        ["files"] = new Dictionary<string, object> { ["Medium"] = info }
                    };
                }
                var grajewoDef = new Dictionary<string, object>((Dictionary<string, object>)catalog[grajewoMaterial])
                {
                    ["cast_shadows"] = false
                };
                var definitions = new Dictionary<string, object>
                {
                    [grajewoMaterial] = grajewoDef,
                    [supraslMaterial] = catalog[supraslMaterial],
                };
                regionImporter.GetMethod("LoadManifestMaterials", BindingFlags.Static | BindingFlags.NonPublic)
                    .Invoke(null, new object[] { result, definitions });
                var regionMaterials = (Dictionary<string, Material>)resultType.GetField("Materials").GetValue(result);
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
                AssertMaterial("landmark_grajewo_church", grajewoMaterial, new[] { 2, 2 }, true, true);
                AssertMaterial("landmark_suprasl_church", supraslMaterial, new[] { 7, 6 }, false, false);

                void AssertMaterial(string prototypeName, string materialId, int[] submeshes, bool runoff, bool noShadow)
                {
                    var prototype = set.prototypes.Single(p => p.name == prototypeName);
                    for (int lod = 0; lod < submeshes.Length; lod++)
                    {
                        var mesh = prototype.lods[lod];
                        int submesh = submeshes[lod];
                        Assert.That(submesh, Is.LessThan(mesh.subMeshCount));
                        Assert.That(mesh.GetIndexCount(submesh), Is.GreaterThan(0));
                        int slot = prototype.materialStart[lod] + submesh;
                        Assert.That(set.materials[slot], Is.SameAs(regionMaterials[materialId]));
                        Assert.That(set.materials[slot].shader.name, Is.EqualTo("Kamion/World PBR"));
                        Assert.That(set.materials[slot].IsKeywordEnabled("_RUNOFF"), Is.EqualTo(runoff));
                        Assert.That(mesh.HasVertexAttribute(VertexAttribute.TexCoord0), Is.True);
                        Assert.That(mesh.HasVertexAttribute(VertexAttribute.TexCoord1), Is.EqualTo(runoff));
                        Assert.That(set.noShadowMaterials.Contains(slot), Is.EqualTo(noShadow));
                    }
                }

                File.WriteAllText(input, "{\"instances\":[{\"p\":\"landmark_test_missing\",\"src\":\"override:test\"}]}");
                var missing = Assert.Throws<TargetInvocationException>(() =>
                    importer.GetMethod("Build").Invoke(null, new object[] { result, new List<string> { input }, null }));
                Assert.That(missing.InnerException, Is.TypeOf<InvalidDataException>());
                Assert.That(missing.InnerException.Message, Does.Contain("override:test").And.Contain("landmark_test_missing"));
                Assert.That(AssetDatabase.LoadAssetAtPath<WorldInstanceSet>(folder + "/Instances.asset"), Is.SameAs(set));
            }
            finally
            {
                resetPbr.Invoke(null, null);
                File.Delete(input);
                if (Directory.Exists(fixture))
                {
                    File.Delete(Path.Combine(fixture, "T_plaster_BaseColor.png"));
                    File.Delete(Path.Combine(fixture, "T_parapet_runoff.png"));
                    Directory.Delete(fixture);
                }
                AssetDatabase.DeleteAsset(root);
            }
        }

        [Test]
        public void LandmarkPreflightChecksSourceHashAndUniquenessAndIgnoresUnrelatedCorruption()
        {
            const string prototype = "landmark_radule_church";
            var importer = Type.GetType("Game.World.Import.InstanceImporter, Game.World.Import.Editor", true);
            var validate = importer.GetMethod("ValidateLandmarks", BindingFlags.NonPublic | BindingFlags.Static);
            string directory = Path.Combine(Application.dataPath, "..", "Library", "HeroPreflight-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(directory);
            try
            {
                string input = Path.Combine(directory, "instances_0_0.json");
                File.WriteAllText(input, $"{{\"instances\":[{{\"p\":\"{prototype}\",\"src\":\"override:radule\"}}]}}");
                string original = Path.Combine(Application.dataPath, "..", "..", "art-source", "world", "landmarks",
                    "radule_church", "radule_church.glb");
                string other = Path.Combine(Application.dataPath, "..", "..", "art-source", "world", "landmarks",
                    "grajewo_church", "grajewo_church.glb");
                string library = Path.Combine(directory, "required.glb");
                File.Copy(other, library);
                File.WriteAllText(Path.Combine(directory, "unrelated.glb"), "broken");
                using var sha = System.Security.Cryptography.SHA256.Create();
                string hash = BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes(original))).Replace("-", "").ToLowerInvariant();
                var requirement = new Dictionary<string, object> { ["file"] = "required.glb", ["sha256"] = hash, ["lod_count"] = 2 };
                var manifest = new Dictionary<string, object> { [prototype] = requirement };
                object Check() => validate.Invoke(null, new object[] { "radule-test", new List<string> { input }, directory, manifest });
                string Error() => Assert.Throws<TargetInvocationException>(() => Check()).InnerException.Message;

                Assert.That(Error(), Does.Contain("missing").And.Contain("radule-test").And.Contain("override:radule").And.Contain("required.glb"));
                File.Copy(original, library, overwrite: true);
                Assert.That(((IDictionary)Check()).Contains(prototype), Is.True);
                requirement["sha256"] = "different";
                Assert.That(Error(), Does.Contain("SHA-256 mismatch"));
                requirement["sha256"] = hash;
                requirement["lod_count"] = 3;
                Assert.That(Error(), Does.Contain(prototype + ".lod2"));
                requirement["lod_count"] = 2;
                File.Copy(original, Path.Combine(directory, "duplicate.glb"));
                Assert.That(Error(), Does.Contain("duplicate mesh nodes").And.Contain("duplicate.glb").And.Contain("required.glb"));
            }
            finally
            {
                Directory.Delete(directory, recursive: true);
            }
        }
    }
}
