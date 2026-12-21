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
        public void VillageFitsMeasuredEnvelopeAndSlope()
        {
            var village=Type.GetType("TileLab.Village, TileLab",true);
            CollectionAssert.AreEqual(new[]{9.75f,15f,17f,3.5f,1f},
                (float[])village.GetMethod("ProbeEnvelope").Invoke(null,null));
            string Classify(string value)=>village.GetMethod("Classify").Invoke(null,new object[]{value,16f,7f}).ToString();
            Assert.AreEqual("Barn",Classify("budynki produkcyjne, us³ugowe i gospodarcze dla rolnictwa"));
            Assert.AreEqual("Utility",Classify("shed"));
            Assert.AreEqual("House",Classify("house"));
            var variant=(Func<string,uint,int>)village.GetMethod("Variant").CreateDelegate(typeof(Func<string,uint,int>));
            Assert.AreEqual(4,new System.Collections.Generic.HashSet<int>(
                System.Linq.Enumerable.Select(System.Linq.Enumerable.Range(0,128),i=>variant(i.ToString(),0))).Count);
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
