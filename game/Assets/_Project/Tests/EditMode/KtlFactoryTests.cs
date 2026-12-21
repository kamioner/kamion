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
