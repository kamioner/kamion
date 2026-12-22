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
