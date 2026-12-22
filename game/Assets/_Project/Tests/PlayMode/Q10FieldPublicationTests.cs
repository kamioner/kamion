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
