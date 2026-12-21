using System;
using System.IO;
using Game.World.Streaming;
using NUnit.Framework;
using TileLab;

namespace Game.Tests
{
    public sealed class KtlFactoryTests
    {
        [Test]
        public void ReviewRouteSharesAllTwentyContactRowsAndMunicipalBends()
        {
            string dir=Environment.GetEnvironmentVariable("KTL_PROFILE_INPUT");
            if (string.IsNullOrEmpty(dir)) Assert.Ignore("Generate review_profiles and set KTL_PROFILE_INPUT");
            var catalog=new KtlCatalog(dir);
            var expected=new int[][] {
                new[]{76161612,76172140,76214188,76260088,76261916},
                new[]{76060220,76064580,76070588,76074972,76098496,76104040,
                      76106648,76107460,76107868,76122644,76126880},
                new[]{76131628,76175672},new[]{76147548},new[]{76106268}
            };
            var south=new System.Collections.Generic.Dictionary<int,string>();
            for(int i=92;i>=87;i--)
            {
                string id="podlaskie-092-0"+i;
                var go=WorldStreamer.KtlRootFactory(id,catalog.Read(id,KtlCatalog.Hash(KtlCatalog.Library),default));
                try
                {
                    var v=go.GetComponent<UnityEngine.MeshCollider>().sharedMesh.vertices;
                    var next=new System.Collections.Generic.Dictionary<int,string>();
                    int bends=0;
                    for(int j=2;j<v.Length;j+=5)
                    {
                        int x=UnityEngine.Mathf.RoundToInt(v[j].x*100);
                        int z=UnityEngine.Mathf.RoundToInt(v[j].z*100);
                        // First two bends on 106582B. Both incident sections must agree.
                        bool bend=i==92 && ((x==101616 && z==-99476) || (x==99708 && z==-101460));
                        if(!bend && Math.Abs(z)!=102400) continue;
                        var row=new string[5];
                        for(int k=-2;k<=2;k++)
                        {
                            var p=UnityEngine.Vector3Int.RoundToInt(v[j+k]*100);
                            row[k+2]=$"{p.x}/{p.y}/{p.z-z}";
                        }
                        Array.Sort(row,StringComparer.Ordinal);
                        string key=string.Join(",",row);
                        if(bend)
                        {
                            bends++;
                            foreach(int k in new[]{-1,1})
                            {
                                Assert.AreEqual(.04f,v[j].y-v[j+k].y,.0001f);
                                Assert.AreEqual(2f,(v[j+k]-v[j]).magnitude,.02f);
                            }
                            if(!south.TryAdd(x,key)) Assert.AreEqual(south[x],key);
                            continue;
                        }
                        int east=76161100+x;
                        if(z<0 && i>87) next.Add(east,key);
                        if(z>0 && i<92)
                        {
                            Assert.AreEqual(south[east],key,id);
                            south.Remove(east);
                        }
                    }
                    if(i==92) { Assert.AreEqual(4,bends); Assert.AreEqual(2,south.Count); }
                    else Assert.IsEmpty(south);
                    if(i>87) CollectionAssert.AreEquivalent(expected[92-i],next.Keys);
                    south=next;
                }
                finally { UnityEngine.Object.DestroyImmediate(go); }
            }
        }

        [Test]
        public void RegisteredFactoryRejectsTruncatedTile()
        {
            Assert.NotNull(WorldStreamer.KtlRootFactory);
            Assert.Throws<InvalidDataException>(() =>
                WorldStreamer.KtlRootFactory("bad",Array.Empty<byte>()));
        }

        [Test]
        public void ManifestSelectsOnlyListedTilesAndMissingReadFails()
        {
            var dir=Directory.CreateDirectory(Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString("N")));
            var flag=WorldStreamer.KtlOverride;
            string previous=WorldStreamer.KtlRootOverride;
            try
            {
                File.WriteAllText(Path.Combine(dir.FullName,"manifest.json"),
                    "{\"generator\":2,\"schema\":2,\"library\":1,\"library_sha256\":\""+KtlCatalog.Library+
                    "\",\"tiles\":{\"listed\":{\"tile\":\"listed\",\"sha256\":\""+new string('0',64)+"\"}}}");
                File.WriteAllBytes(Path.Combine(dir.FullName,"unlisted.ktl"),Array.Empty<byte>());
                WorldStreamer.KtlRootOverride=dir.FullName;
                WorldStreamer.KtlOverride=false;
                Assert.IsFalse(WorldStreamer.KtlTileAvailable("listed"));
                WorldStreamer.KtlOverride=true;
                Assert.IsTrue(WorldStreamer.KtlTileAvailable("listed"));
                Assert.IsFalse(WorldStreamer.KtlTileAvailable("unlisted"));
                Assert.Throws<FileNotFoundException>(() =>
                    WorldStreamer.Catalog.Read("listed",KtlCatalog.Hash(KtlCatalog.Library),default));
            }
            finally
            {
                WorldStreamer.KtlRootOverride=previous;
                WorldStreamer.KtlOverride=flag;
                dir.Delete(true);
            }
        }
    }
}
