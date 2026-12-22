using System.Collections;
using System.IO;
using Game.World.Streaming;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Game.Tests
{
    public class Q10FieldPublicationTests
    {
        [UnityTest]
        public IEnumerator StagedNmtKeepsMacroProjectionAndReleasesOwnedObjects()
        {
            string dir = System.Environment.GetEnvironmentVariable("KTL_INPUT")
                ?? @"F:\kamion-archiwum\ktl-podlasie";
            var template = Resources.Load<Material>("Q10Field");
            Assert.IsTrue(template && template.shader.isSupported);
            Assert.AreEqual("TileLab/Q10Field", template.shader.name);
            foreach (string suffix in new[] { "109-078", "110-078", "109-078" })
            {
                string id = "podlaskie-" + suffix;
                var bytes = File.ReadAllBytes(Path.Combine(dir, id + ".ktl"));
                GameObject root = null;
                Material terrain = null;
                Texture cover = null;
                try
                {
                    using (var stages = WorldStreamer.KtlStages(id, bytes))
                    {
                        while (stages.MoveNext())
                        {
                            if (stages.Current)
                            {
                                root = stages.Current;
                                break;
                            }
                            yield return null;
                        }
                    }
                    Assert.IsTrue(root != null, id);
                    root.SetActive(true);
                    root.transform.position += new Vector3(-4096.25f, 0, 2048.5f);
                    yield return null;
                    foreach (var renderer in root.GetComponentsInChildren<MeshRenderer>(true))
                    {
                        var m = renderer.sharedMaterial;
                        if (!m || m.name != "NMT") continue;
                        if (cover) Assert.AreSame(cover, m.mainTexture, id);
                        Assert.AreSame(template.shader, m.shader);
                        foreach (var key in new[] { "_Q10Grass", "_Q10Macro" })
                        {
                            var texture = m.GetTexture(key);
                            Assert.IsTrue(texture != null);
                            Assert.AreSame(template.GetTexture(key), texture);
                            Assert.AreEqual(key.Replace("_Q10", "T_World_"), texture.name);
                        }
                        long e = System.BitConverter.ToInt64(bytes, 24) + 102400;
                        long n = System.BitConverter.ToInt64(bytes, 32) + 102400;
                        Assert.AreEqual(new Vector4(e % 700 * .01f, n % 700 * .01f,
                            e % 5300 * .01f, n % 5300 * .01f), m.GetVector("_Q10Phase"));
                        Assert.AreEqual(new Vector4(e % 204800 * .01f, n % 204800 * .01f, 0, 0),
                            m.GetVector("_Q10Rows"));
                        terrain = m;
                        cover = m.mainTexture;
                        Assert.AreEqual("KTL cover", cover.name);
                        Assert.AreEqual(1024, cover.width);
                        Assert.AreEqual(1024, cover.height);
                        Assert.AreEqual(Vector2.one / (2048f * .2f), m.mainTextureScale);
                        Assert.AreEqual(Vector2.one * .5f, m.mainTextureOffset);
                    }
                    Assert.IsTrue(cover != null, id);
                }
                finally
                {
                    Object.Destroy(root);
                }
                yield return null;
                yield return null;
                Assert.IsTrue(cover == null, id + " retained macro texture");
                Assert.IsTrue(terrain == null, id + " retained NMT material");
            }
        }
    }
}
