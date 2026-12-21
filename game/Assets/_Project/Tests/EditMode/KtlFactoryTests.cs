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
        public void CurvedShouldersShareOneRowAndRejectFoldedRims()
        {
            // WORKING_VALUE synthetic bend. Both halves own only their intervals.
            var rows=new ContactStrip.Point[15];
            for(int j=0;j<3;j++)
            for(int k=0;k<5;k++)
            {
                int x=new[]{-375,-300,0,300,375}[k];
                rows[j*5+k]=new ContactStrip.Point(x+(j==2?100:0),
                    k==0?96:k==4?93:100,500*j-x*j/10);
            }
            ContactStrip Build() => new ContactStrip(new[]{
                new ContactStrip.Part(1,0,new ArraySegment<ContactStrip.Point>(rows,0,10).ToArray()),
                new ContactStrip.Part(1,1,new ArraySegment<ContactStrip.Point>(rows,5,10).ToArray())});
            using var strip=Build();
            Assert.AreEqual(16,strip.TriangleCount);
            foreach(int k in new[]{0,4})
            {
                var saved=rows[5+k];
                rows[5+k]=rows[7];
                Assert.Throws<ArgumentException>(()=>Build());
                rows[5+k]=saved;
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
