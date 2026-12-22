using NUnit.Framework;
using UnityEngine;
using Game.World.Streaming;

public partial class Q10FixStream : UnityEngine.Object
{
    class Tile
    {
        public int index;
        public bool ktl=true,ktlFailed,ktlRegister,ktlActivateRoot=true,ktlValidated;
        public int ktlRegisteredFrame=-1,nextChunk,ktlTransientAttempts;
        public float loadStart,ktlRetryAt;
        public string ktlFailureReason;
        public Task<byte[]> ktlRead;
        public CancellationTokenSource ktlCancel;
        public IEnumerator<GameObject> ktlStages;
        public WorldRegionRoot root;
        public Cooker cooker;
        public GameObject[] chunks=Array.Empty<GameObject>();
    }
    class Cooker { public void BeginCook(){} public bool PollCook(int n)=>true; }
    enum TileState { Loading, Activating, Unloaded }
    class Region { public string id="test"; public double anchorX,anchorY; }
    static class Graph { public static Region[] Tiles={new(),new()}; }
    class States
    {
        public TileState[] state=new TileState[2];
        public TileState StateOf(int i)=>state[i];
    }
    States Policy=new();
    Tile[] m_Tiles;
    bool KtlEnabled=true;
    Func<string,byte[],IEnumerator<GameObject>> KtlStages;
    Func<string,byte[],GameObject> KtlRootFactory;
    Func<string,int,bool> allowChunk;
    int collidersPerFrame=1,activationBudgetMs=4;
    System.Diagnostics.Stopwatch m_Clock=new();
    float LastLoadMs;
    int rects,refreshed;
    bool closed;
    const int KtlTransientMaxAttempts=3;
    const float KtlTransientRetryDelayS=1f;
    static bool IsTransientKtlReadError(System.Exception error)=>false;
    static string DescribeKtlError(System.Exception error)=>error==null?"unknown error":error.GetType().Name;
    void Clear(Tile t){ t.root=null; t.chunks=System.Array.Empty<GameObject>(); t.ktlRegister=false; t.ktlActivateRoot=false; }
    void RegisterKtl(Tile t){}
    void MarkMissing(int i, bool transient=false, bool keepAvailable=false)=>Policy.state[i]=TileState.Unloaded;
    void PushFarRects()=>rects=m_Tiles.Count(t=>t.root!=null);
    void RefreshEdgesAround(int i)
    {
        refreshed++;
        closed=Policy.StateOf(i)==TileState.Unloaded && m_Tiles[i].root==null;
        PushFarRects();
    }
    class Steps : IEnumerator<GameObject>
    {
        public Action run;
        public int moves,returns;
        public bool MoveNext(){ moves++; run?.Invoke(); return true; }
        public GameObject Current=>null;
        object System.Collections.IEnumerator.Current=>Current;
        public void Reset()=>throw new NotSupportedException();
        public void Dispose()=>returns++;
    }

    [SetUp]
    public void Init()
    {
        Policy=new();
        cursor=refreshed=rects=0;
        closed=false;
        m_Tiles=new[]{new Tile(),new Tile{index=1}};
        Publication=new KtlFrame(()=>0);
    }

    [Test]
    public void ColliderLostAfterActivation()
    {
        var t=m_Tiles[0];
        t.root=new WorldRegionRoot{gameObject=new GameObject{Ready=true}};
        Policy.state[0]=TileState.Activating;
        ProgressActivation();
        Assert.AreEqual(1,rects);
        t.root.gameObject.invalid=true;
        ProgressActivation();
        Assert.IsTrue(t.ktlFailed);
        Assert.AreEqual(0,rects);
        Assert.IsTrue(closed);
        Assert.AreEqual(1,refreshed);
    }

    [TestCase(0)]
    [TestCase(4)]
    public void NextTileOnlyWithinBudget(int cost)
    {
        double clock=0;
        Publication=new KtlFrame(()=>clock);
        var second=new Steps();
        m_Tiles[0].ktlStages=new Steps{run=()=>{clock+=cost; throw new InvalidDataException();}};
        m_Tiles[1].ktlStages=second;
        ProgressKtlLoads();
        Assert.IsTrue(m_Tiles[0].ktlFailed);
        Assert.AreEqual(cost<4 ? 1 : 0,second.moves);
    }

    [Test]
    public void RetireInsideMoveNext()
    {
        var t=m_Tiles[0];
        var replacement=new TaskCompletionSource<byte[]>();
        using var cancel=new CancellationTokenSource();
        var old=new Steps{run=()=>{
            ObserveKtlRead(t);
            t.ktlRead=replacement.Task;
            t.ktlCancel=cancel;
            throw new InvalidDataException();
        }};
        t.ktlStages=old;
        ProgressKtlLoads();
        Assert.AreEqual(1,old.returns);
        Assert.IsFalse(t.ktlFailed);
        Assert.AreSame(replacement.Task,t.ktlRead);
        Assert.AreSame(cancel,t.ktlCancel);
        Assert.IsFalse(cancel.IsCancellationRequested);
    }
}

