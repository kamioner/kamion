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
        public void VillageFitsMeasuredEnvelopeAndSlope()
        {
            var points=new System.Collections.Generic.List<UnityEngine.Vector2>
                { new(0,0),new(16,0),new(16,7),new(0,7) };
            var ring=new BuildingJobs.Ring { Count=4 };
            var house=new BuildingJobs.House { RingCount=1 };
            var cells=new System.Collections.Generic.List<BuildingJobs.Opening>();
            Village.Plan(ref house,"sample",0,"barn","1030",6,4,6,float.NaN,ring,points,
                p=>10+p.y/7,new(){-1,-1,-1,-1},new(),cells);
            Assert.AreEqual(9.75f,house.Ground);
            Assert.AreEqual(15,house.Eave);
            Assert.AreEqual(17,house.Ridge);
            Assert.AreEqual(3.5f,house.RidgeOffset);
            Assert.IsTrue(cells.Exists(c=>c.Width==3.15f));
            Assert.AreEqual(Village.Kind.Barn,Village.Classify("budynki produkcyjne, usługowe i gospodarcze dla rolnictwa",16,7));
            Assert.AreEqual(Village.Kind.Utility,Village.Classify("shed",16,7));
            Assert.AreEqual(Village.Kind.House,Village.Classify("house",16,7));
            Assert.AreEqual(4,new System.Collections.Generic.HashSet<int>(
                System.Linq.Enumerable.Select(System.Linq.Enumerable.Range(0,128),i=>Village.Variant(i.ToString(),0))).Count);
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

