using System;
using System.IO;
using NUnit.Framework;
using TileLab;

namespace Game.Tests
{
    public sealed class Q10FixManifest
    {
        const string Valid=KtlCatalog.Library;

        static void Catalog(string hash,string fields,string library=Valid)
        {
            var dir=Directory.CreateDirectory(Path.Combine(Path.GetTempPath(),"Q10Fix"+Guid.NewGuid().ToString("N")));
            try
            {
                File.WriteAllText(Path.Combine(dir.FullName,"manifest.json"),
                    "{\"generator\":2,\"schema\":2,\"library\":1,\"library_sha256\":\""+library+
                    "\",\"tiles\":{\"t\":{\"tile\":\"t\",\"sha256\":\""+hash+"\""+fields+"}}}");
                Assert.IsTrue(new KtlCatalog(dir.FullName).Contains("t"));
            }
            finally { dir.Delete(true); }
        }

        const string Fields=",\"generator\":2,\"bytes\":1024";

        [TestCase("+1",64)]
        [TestCase("z",64)]
        [TestCase("0",63)]
        [TestCase("0",65)]
        public void InvalidEntry(string prefix,int length)
        {
            string hash=prefix.PadRight(length,prefix[0]=='z' ? 'z' : '0');
            Assert.Throws<InvalidDataException>(()=>Catalog(hash,Fields));
        }

        [TestCase(",\"generator\":2")]
        [TestCase(",\"bytes\":1024")]
        [TestCase(",\"bytes\":1024,\"generator\":1")]
        [TestCase(",\"bytes\":-1,\"generator\":2")]
        [TestCase(",\"bytes\":1.5,\"generator\":2")]
        public void RequiredEntryFields(string fields)
        {
            Assert.Throws<InvalidDataException>(()=>Catalog(Valid,fields));
        }

        [TestCase("+1",64)]
        [TestCase("z",64)]
        [TestCase("0",63)]
        [TestCase("0",65)]
        public void ProviderRejectsBeforeScheduling(string prefix,int length)
        {
            using var provider=new KtlProvider((id,data,read,sha)=>null,4096,4096);
            string hash=prefix.PadRight(length,prefix[0]=='z' ? 'z' : '0');
            Assert.Throws<ArgumentException>(()=>provider.Load("t",null,null,hash,Valid));
            Assert.Throws<ArgumentException>(()=>provider.Load("t",null,null,Valid,hash));
            Assert.AreEqual(0,provider.LibraryCount);
            Assert.AreEqual(0,provider.ResidentRequests);
        }

        [Test]
        public void BothHexCases()
        {
            Catalog(Valid,Fields);
            Catalog(Valid.ToUpperInvariant(),Fields,Valid.ToUpperInvariant());
            CollectionAssert.AreEqual(KtlCatalog.Hash(Valid),KtlCatalog.Hash(Valid.ToUpperInvariant()));
            using var provider=new KtlProvider((id,data,read,sha)=>null,4096,4096);
            provider.Load("t","Q10Fix-missing.ktl","Q10Fix-missing.lib",Valid.ToUpperInvariant(),Valid);
            provider.Load("u","Q10Fix-missing.ktl","Q10Fix-missing.lib",Valid,Valid.ToUpperInvariant());
            Assert.AreEqual(2,provider.ResidentRequests);
        }
    }
}
