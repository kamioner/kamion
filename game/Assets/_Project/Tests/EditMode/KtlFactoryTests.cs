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
        public void MarginFadesSymmetricallyIntoAllCuts()
        {
            var method=Type.GetType("TileLab.KtlMargins, TileLab",true).GetMethod("EdgeWeight");
            for(int i=0;i<3;i++)
                foreach(var index in new[]{1024*12+i,1024*13-1-i,1024*i+12,1024*(1023-i)+12})
                    Assert.AreEqual(i*.5f,method.Invoke(null,new object[]{index}));
        }

        [Test]
        public void VerticalCornerFillsOnlyMissingHorizontalSamples()
        {
            var type=Type.GetType("TileLab.KtlRoot+CoverBorder, TileLab",true);
            var border=Activator.CreateInstance(type,true);
            var edge=(UnityEngine.Color32[])type.GetField("edge",System.Reflection.BindingFlags.NonPublic |
                System.Reflection.BindingFlags.Instance).GetValue(border);
            var pixels=new UnityEngine.Color32[1024*1024];
            edge[2048]=new UnityEngine.Color32(1,2,3,255);
            edge[3072]=edge[2048];
            edge[1023]=new UnityEngine.Color32(4,5,6,255);
            type.GetMethod("Publish").Invoke(border,new object[]{pixels});
            Assert.AreEqual(edge[2048],pixels[0]);
            Assert.AreEqual(edge[1023],pixels[1023]);
        }

        [Test]
        public void BakedCanopyCannotEraseBorder()
        {
            var decode=Type.GetType("TileLab.KtlRoot, TileLab",true).GetMethod("DecodeCanopy",
                System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Static);
            var bytes=new byte[24*24*4];
            bytes[0]=91;
            var colors=(UnityEngine.Color32[])decode.Invoke(null,new object[]{bytes});
            Assert.AreEqual(91,colors[0].r);
            foreach(var pixel in colors) Assert.AreEqual(255,pixel.a);
            var error=Assert.Throws<System.Reflection.TargetInvocationException>(
                ()=>decode.Invoke(null,new object[]{new byte[bytes.Length-1]}));
            Assert.IsInstanceOf<InvalidDataException>(error.InnerException);
        }

        [Test]
        public void PartiallyDecodedTileClosesOnlyOpenedReaders()
        {
            var type=Type.GetType("TileLab.KtlRoot+Prepared, TileLab",true);
            var partial=System.Runtime.Serialization.FormatterServices.GetUninitializedObject(type);
            using var cover=new MemoryStream();
            using var buildings=new MemoryStream();
            type.GetField("cover").SetValue(partial,new BinaryReader(cover));
            type.GetField("buildings").SetValue(partial,new BinaryReader(buildings));
            type.GetMethod("ReleaseReaders").Invoke(partial,null);
            Assert.IsFalse(cover.CanRead);
            Assert.IsFalse(buildings.CanRead);
        }

        [Test]
        public void GroundWeightsAreBoundedAndMonotone()
        {
            Assert.AreEqual(1f,KtlProbeMethods.Call<float>("SceneWeight",-1));
            Assert.AreEqual(.5f,KtlProbeMethods.Call<float>("SceneWeight",16));
            Assert.AreEqual(0f,KtlProbeMethods.Call<float>("SceneWeight",32));
            for(int i=1;i<=33;i++)
                Assert.LessOrEqual(KtlProbeMethods.Call<float>("SceneWeight",i),KtlProbeMethods.Call<float>("SceneWeight",i-1));
            Assert.IsNull(KtlProbeMethods.Call<byte[]>("SceneMasks","other"));
        }

        [Test]
        public void AllTilesAndActivationShareOneClock()
        {
            double now=0;
            var frame=new KtlFrame(()=>now);
            frame.Begin(11);
            using(frame.Measure()) now+=2.5;
            frame.Begin(11);
            now+=40; // worker gap
            using(frame.Measure()) { now+=1.5; Assert.IsFalse(frame.Available); }
            Assert.AreEqual(4,frame.Ms);
            Assert.IsFalse(frame.Available);
            frame.Begin(12);
            Assert.IsTrue(frame.Available);
            using(frame.Measure()) now+=101;
            Assert.AreEqual(101,frame.Ms);
        }

        [Test]
        public void ForestResamplingIsStableAndExcludesWaterRoadsAndDuplicates()
        {
            var forest=new KtlForest();
            for(int j=0;j<64;j++)
            {
                forest.Span(j,0,64,2);
                if (j>=16 && j<32) forest.Span(j,16,32,5);
            }
            forest.Road(-1000,-1024,-1000,-896,4);
            var seed=new KtlForest.Seed(0,16,0,10,false);
            forest.Add(-1010,-1010,seed);
            forest.Add(-1010,-1010,seed);
            var seen=new System.Collections.Generic.HashSet<(int,int)>();
            var order=new System.Collections.Generic.List<(int,int,float)>();
            forest.Visit(320000,290000,(x,z,s,yaw)=>{
                Assert.IsTrue(seen.Add((x,z)));
                Assert.Greater(Math.Abs(x+1000),4);
                Assert.IsFalse(x>=-992 && x< -960 && z>=-992 && z< -960);
                order.Add((x,z,yaw));
            });
            Assert.Greater(forest.Accepted,0);
            Assert.Greater(forest.Candidates,forest.Accepted);
            int i=0;
            forest.Visit(320000,290000,(x,z,s,yaw)=>Assert.AreEqual(order[i++],(x,z,yaw)));
            Assert.AreEqual(order.Count,i);
        }

        [Test]
        public void ForestRequiresBothCoverAndPointData()
        {
            var empty=new KtlForest();
            empty.Span(0,0,1024,2);
            empty.Visit(0,0,(_,_,_,_)=>Assert.Fail());
            var water=new KtlForest();
            water.Span(0,0,1024,5);
            water.Add(0,0,new KtlForest.Seed(0,12,0,0,false));
            water.Visit(0,0,(_,_,_,_)=>Assert.Fail());
        }

        [Test]
        public void VillagePreservesSlopeAndOnlyInfersStoreysFromTaggedHeight()
        {
            var probe=Type.GetType("TileLab.Village, TileLab",true).GetMethod("ProbeStoreys");
            var result=(int[])probe.Invoke(null,new object[]{true});
            Assert.AreEqual(2,result[0]);
            Assert.AreEqual(8,result[1]);
            Assert.AreEqual(1,result[2]);
            Assert.GreaterOrEqual(result[3],4);
            Assert.AreEqual(1,result[4]);
            CollectionAssert.AreEqual(new[]{1,4,1,0,1},(int[])probe.Invoke(null,new object[]{false}));
        }

        [Test]
        public void VillageFitsMeasuredEnvelopeAndSlope()
        {
            var village=Type.GetType("TileLab.Village, TileLab",true);
            CollectionAssert.AreEqual(new[]{9.75f,15f,17f,3.5f,1f},
                (float[])village.GetMethod("ProbeEnvelope").Invoke(null,null));
            string Classify(string value)=>village.GetMethod("Classify").Invoke(null,new object[]{value,16f,7f}).ToString();
            Assert.AreEqual("Barn",Classify("budynki produkcyjne, usługowe i gospodarcze dla rolnictwa"));
            Assert.AreEqual("Utility",Classify("shed"));
            Assert.AreEqual("House",Classify("house"));
            var variant=(Func<string,uint,int>)village.GetMethod("Variant").CreateDelegate(typeof(Func<string,uint,int>));
            Assert.AreEqual(4,new System.Collections.Generic.HashSet<int>(
                System.Linq.Enumerable.Select(System.Linq.Enumerable.Range(0,128),i=>variant(i.ToString(),0))).Count);
        }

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
        public void CurvedShouldersShareOneRowAndRejectFoldedRims()
        {
            var probe=(Func<int,int>)Type.GetType("TileLab.ContactStrip, TileLab",true)
                .GetMethod("ProbeBend").CreateDelegate(typeof(Func<int,int>));
            Assert.AreEqual(16,probe(-1));
            foreach(int k in new[]{0,4}) Assert.Throws<ArgumentException>(()=>probe(k));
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
                    "\",\"tiles\":{\"listed\":{\"tile\":\"listed\",\"generator\":2,\"bytes\":1024,\"sha256\":\""+new string('0',64)+"\"}}}");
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
