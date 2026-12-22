using NUnit.Framework;
using TileLab;
using UnityEngine;

namespace TileLab
{
    public partial class KtlRoot
    {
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
        int published=0;
        IEnumerator<GameObject> Stages()
        {
            foreach(var step in owner.Q10FixPrepare(()=>{
                entered.Set();
                try
                {
                    if(!release.Wait(TimeSpan.FromSeconds(5))) throw new TimeoutException("Dispose waited for worker");
                    if(fail) throw new InvalidDataException("Q10Fix worker");
                }
                finally { finished.Set(); }
            })) yield return null;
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
            Assert.IsNull(tile.ktlStages);
        }
        finally
        {
            release.Set();
            Assert.IsTrue(finished.Wait(TimeSpan.FromSeconds(5)));
        }
        ProgressKtlLoads();
        Assert.AreEqual(0,published);
    }
}
