using NUnit.Framework;
using TileLab;

namespace Game.Tests
{
    public sealed class Q10FixProvider
    {
        const string Valid=KtlCatalog.Library;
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
            using var provider=new KtlProvider((id,data,read,sha)=>null,4096,4096);
            provider.Load("t","Q10Fix-missing.ktl","Q10Fix-missing.lib",Valid.ToUpperInvariant(),Valid);
            provider.Load("u","Q10Fix-missing.ktl","Q10Fix-missing.lib",Valid,Valid.ToUpperInvariant());
            Assert.AreEqual(2,provider.ResidentRequests);
        }
    }
}
