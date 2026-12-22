using NUnit.Framework;
using TileLab;
using UnityEngine;

namespace TileLab
{
    public partial class KtlRoot
    {
        public void Q10FixRelease(Action release)=>AfterWorker(release);
        public IEnumerable<int> Q10FixPrepare(Action work)
        {
            streaming=true;
            return Prepare(work);
        }
    }
}

public partial class Q10FixStream
{
    [TestCase(true)]
    [TestCase(false)]
    public void WithdrawBlockedWorker(bool fail)
    {
        using var entered=new ManualResetEventSlim();
        using var release=new ManualResetEventSlim();
        using var finished=new ManualResetEventSlim();
        var owner=new KtlRoot();
        var tile=m_Tiles[0];
        int published=0,returns=0;
        using var returned=new ManualResetEventSlim();
        var reader=new BinaryReader(new MemoryStream(new byte[]{42}));
        var pool=System.Buffers.ArrayPool<byte>.Shared;
        var buffer=pool.Rent(1);
        int value=0;
        IEnumerator<GameObject> Stages()
        {
            try
            {
                foreach(var step in owner.Q10FixPrepare(()=>{
                entered.Set();
                try
                {
                    if(!release.Wait(TimeSpan.FromSeconds(5))) throw new TimeoutException("Dispose waited for worker");
                    value=buffer[0]=reader.ReadByte();
                    if(fail) throw new InvalidDataException("Q10Fix worker");
                }
                finally { finished.Set(); }
                })) yield return null;
            }
            finally
            {
                owner.Q10FixRelease(()=>{
                    reader.Dispose();
                    pool.Return(buffer);
                    Interlocked.Increment(ref returns);
                    returned.Set();
                });
            }
            published++;
            yield return new GameObject();
        }
        tile.ktlStages=Stages();
        ProgressKtlLoads();
        Assert.IsTrue(entered.Wait(TimeSpan.FromSeconds(5)));
        try
        {
            ObserveKtlRead(tile);
            Assert.IsFalse(finished.IsSet);
            Assert.AreEqual(0,returns);
            Assert.IsNull(tile.ktlStages);
        }
        finally
        {
            release.Set();
            Assert.IsTrue(finished.Wait(TimeSpan.FromSeconds(5)));
        }
        ProgressKtlLoads();
        Assert.IsTrue(returned.Wait(TimeSpan.FromSeconds(5)));
        Assert.AreEqual(42,value);
        Assert.AreEqual(1,returns);
        Assert.AreEqual(0,published);
    }
}
