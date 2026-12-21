using System.Collections;
using System.IO;
using Game.World;
using Game.World.Streaming;
using NUnit.Framework;
using TileLab;
using UnityEngine;
using UnityEngine.TestTools;

namespace Game.Tests
{
    public sealed class KtlFactoryPlayTests
    {
        [UnityTest]
        public IEnumerator StageThreeTilePublishesMeshesContactAndInstancesThenReleasesThem()
        {
            const string id="podlaskie-055-095";
            Assert.NotNull(WorldStreamer.KtlRootFactory);
            string dir=System.Environment.GetEnvironmentVariable("KTL_INPUT") ?? @"F:\kamion-archiwum\ktl-podlasie";
            if (!File.Exists(Path.Combine(dir,"manifest.json"))) Assert.Ignore("Set KTL_INPUT to stage 3");
            var bytes=new KtlCatalog(dir).Read(id,KtlCatalog.Hash(KtlCatalog.Library),default);
            Assert.Throws<InvalidDataException>(() => WorldStreamer.KtlRootFactory("wrong",bytes));
            var root=WorldStreamer.KtlRootFactory(id,bytes);
            Mesh contact=null;
            WorldInstanceSet set=null;
            try
            {
                Assert.AreEqual(id,root.GetComponent<WorldRegionRoot>().regionId);
                foreach (string name in new[]{"NMT","Walls","Roofs","Asphalt","Gravel"})
                    Assert.Greater(root.transform.Find(name).GetComponent<MeshFilter>().sharedMesh.vertexCount,0,name);
                contact=root.GetComponent<MeshCollider>().sharedMesh;
                Assert.AreEqual("KTL contact",contact.name);
                Assert.Greater(contact.vertexCount,0);
                set=root.GetComponent<WorldInstances>().set;
                Assert.AreEqual(1713,set.matrices.Length);
            }
            finally { Object.Destroy(root); }
            yield return null;
            yield return null;
            Assert.IsTrue(contact==null && set==null);
        }
    }
}
