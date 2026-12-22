using System;
using System.IO;
using Game.Editor.Build;
using Game.Rendering;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Game.Tests
{
    public class TreeImpostorImportTests
    {
        [Test]
        public void SharedPrototype_ReusesMatchingLibraryAndSeparatesRegionalVariant()
        {
            var method = Type.GetType("Game.World.Import.InstanceImporter, Game.World.Import.Editor", true)
                .GetMethod("SharedPrototype", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
            string folder = "PrototypeTest_" + Guid.NewGuid().ToString("N").Substring(0, 10);
            string root = "Assets/" + folder;
            AssetDatabase.CreateFolder("Assets", folder);
            Mesh Import(string region, float height)
            {
                var mesh = new Mesh { name = "tree.lod0",
                    vertices = new[] { Vector3.zero, Vector3.up * height, Vector3.right },
                    triangles = new[] { 0, 1, 2 } };
                mesh.UploadMeshData(true);
                return (Mesh)method.Invoke(null, new object[] { root + "/" + region, mesh });
            }
            try
            {
                var first = Import("one", 1f);
                AssetDatabase.SaveAssets();
                Assert.AreEqual(first, Import("two", 1f));
                Assert.AreNotEqual(first, Import("two", 2f));
                Assert.AreEqual(first, Import("one", 1f));
            }
            finally { AssetDatabase.DeleteAsset(root); }
        }

        [Test]
        public void MeshKey_RequiresMatchingPackedDataAndSlotsAfterUpload()
        {
            var method = Type.GetType("Game.World.Import.RegionImporter, Game.World.Import.Editor", true)
                .GetMethod("MeshKey");
            string Key(Mesh mesh) => (string)method.Invoke(null, new object[] { mesh });
            var a = new Mesh { name = "road", vertices = new[] { Vector3.zero, Vector3.up, Vector3.right },
                triangles = new[] { 0, 1, 2, 2, 1, 0 } };
            var b = UnityEngine.Object.Instantiate(a);
            try
            {
                b.name = a.name;
                a.UploadMeshData(true);
                Assert.AreEqual(Key(a), Key(b));
                b.triangles = new[] { 2, 1, 0, 0, 1, 2 };
                Assert.AreNotEqual(Key(a), Key(b));
                b.subMeshCount = 2;
                b.SetTriangles(new[] { 0, 1, 2 }, 0);
                b.SetTriangles(new[] { 2, 1, 0 }, 1);
                Assert.AreNotEqual(Key(a), Key(b));
                b.triangles = new[] { 0, 1, 2, 2, 1, 0 };
                b.vertices = new[] { Vector3.zero, Vector3.one, Vector3.right };
                Assert.AreNotEqual(Key(a), Key(b));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(a);
                UnityEngine.Object.DestroyImmediate(b);
            }
        }

        [Test]
        public void SharedTexture_SeparatesContentAndSamplerAcrossRegions()
        {
            var type = Type.GetType("Game.World.Import.InstanceImporter, Game.World.Import.Editor", true);
            var resultType = type.Assembly.GetType("Game.World.Import.RegionImporter+Result", true);
            string root = "Assets/_Generated/SharedTest_" + Guid.NewGuid().ToString("N").Substring(0, 12);
            string source = Path.Combine(EditorTools.ProjectRoot, "Temp", Guid.NewGuid().ToString("N").Substring(0, 12) + "-27981.png");
            string Import(string region, bool clamp)
            {
                var result = Activator.CreateInstance(resultType);
                resultType.GetField("Dir").SetValue(result, root + "/" + region);
                var tex = (Texture2D)type.GetMethod("ImportTexture").Invoke(null, new object[] { result, source, clamp, false });
                Assert.IsNotNull(tex);
                return AssetDatabase.GetAssetPath(tex);
            }
            try
            {
                File.Copy(Path.Combine(EditorTools.RepoRoot, "art-source/world/vegetation/impostor_tree_alder_0_n.png"), source);
                string original = Import("one", true);
                Assert.AreEqual(original, Import("two", true));
                Assert.AreNotEqual(original, Import("two", false));
                File.Copy(Path.Combine(EditorTools.RepoRoot, "art-source/world/vegetation/impostor_tree_alder_0.png"), source, true);
                Assert.AreNotEqual(original, Import("two", true));
                Assert.AreEqual(TextureWrapMode.Clamp, AssetDatabase.LoadAssetAtPath<Texture2D>(original).wrapMode);
            }
            finally
            {
                File.Delete(source);
                AssetDatabase.DeleteAsset(root);
            }
        }

        [Test]
        public void SharedTexture_ReimportsWhenInterruptedWriteLeavesPngWithoutMeta()
        {
            var type = Type.GetType("Game.World.Import.InstanceImporter, Game.World.Import.Editor", true);
            var resultType = type.Assembly.GetType("Game.World.Import.RegionImporter+Result", true);
            string root = "Assets/_Generated/SharedTest_" + Guid.NewGuid().ToString("N").Substring(0, 12);
            string source = Path.Combine(EditorTools.ProjectRoot, "Temp", Guid.NewGuid().ToString("N").Substring(0, 12) + "-resume.png");
            string Import()
            {
                var result = Activator.CreateInstance(resultType);
                resultType.GetField("Dir").SetValue(result, root + "/one");
                var tex = (Texture2D)type.GetMethod("ImportTexture").Invoke(null, new object[] { result, source, true, false });
                Assert.IsNotNull(tex);
                return AssetDatabase.GetAssetPath(tex);
            }
            try
            {
                File.Copy(Path.Combine(EditorTools.RepoRoot, "art-source/world/vegetation/impostor_tree_alder_0_n.png"), source);
                string path = Import();
                string full = Path.Combine(EditorTools.ProjectRoot, path);
                byte[] bytes = File.ReadAllBytes(full);
                Assert.IsTrue(AssetDatabase.DeleteAsset(path));
                Directory.CreateDirectory(Path.GetDirectoryName(full));
                File.WriteAllBytes(full, bytes);
                Assert.IsFalse(File.Exists(full + ".meta"));
                Assert.IsNull(AssetImporter.GetAtPath(path));
                string resumed = Import();
                Assert.AreEqual(path, resumed);
                Assert.IsTrue(File.Exists(full + ".meta"));
                Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<Texture2D>(resumed));
            }
            finally
            {
                File.Delete(source);
                AssetDatabase.DeleteAsset(root);
            }
        }

        [TestCase("impostor_tree_alder_0.png", false, 4096, true)]
        [TestCase("impostor_tree_pineyoung_0.png", false, 2048, false)]
        [TestCase("impostor_tree_alder_0_n.png", true, 1024, false)]
        public void ImportTexture_AppliesStandaloneOverrideOnlyToFullSizeAlbedo(
            string file, bool linear, int expectedSize, bool fullSizeAlbedo)
        {
            string name = "TreeImpostorImportTests_" + Guid.NewGuid().ToString("N");
            string dir = "Assets/_Generated/" + name;
            if (!AssetDatabase.IsValidFolder("Assets/_Generated"))
                AssetDatabase.CreateFolder("Assets", "_Generated");
            AssetDatabase.CreateFolder("Assets/_Generated", name);
            AssetDatabase.CreateFolder(dir, "Textures");
            try
            {
                string source = Path.Combine(EditorTools.RepoRoot, "art-source/world/vegetation", file);
                Assert.IsTrue(File.Exists(source), source);
                var importerType = Type.GetType("Game.World.Import.InstanceImporter, Game.World.Import.Editor", true);
                var resultType = importerType.Assembly.GetType("Game.World.Import.RegionImporter+Result", true);
                var result = Activator.CreateInstance(resultType);
                resultType.GetField("Dir").SetValue(result, dir);
                var texture = (Texture2D)importerType.GetMethod("ImportTexture")
                    .Invoke(null, new object[] { result, source, true, linear });
                var importer = (TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(texture));

                Assert.IsTrue(importer.mipmapEnabled);
                if (fullSizeAlbedo)
                {
                    Assert.AreEqual(PcGraphicsTiers.TreeImpostorAlbedoGroup, importer.mipmapLimitGroupName);
                    Assert.IsFalse(importer.ignoreMipmapLimit);
                }
                else Assert.IsTrue(string.IsNullOrEmpty(importer.mipmapLimitGroupName));

                var standalone = importer.GetPlatformTextureSettings("Standalone");
                Assert.AreEqual(fullSizeAlbedo, standalone.overridden);
                Assert.AreEqual(expectedSize, standalone.overridden ? standalone.maxTextureSize : importer.maxTextureSize);
                if (standalone.overridden)
                {
                    Assert.AreEqual(TextureImporterFormat.DXT5, standalone.format);
                    Assert.IsFalse(standalone.crunchedCompression);
                }

                var android = importer.GetPlatformTextureSettings("Android");
                Assert.IsTrue(android.overridden);
                Assert.AreEqual(linear ? 1024 : 2048, android.maxTextureSize);
                Assert.AreEqual(TextureImporterFormat.ASTC_6x6, android.format);
            }
            finally { AssetDatabase.DeleteAsset(dir); }
        }
    }
}
