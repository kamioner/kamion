using TileLab;
using UnityEngine;
using System.Security.Cryptography;

namespace Unity.Jobs
{
    public struct JobHandle { public bool IsCompleted => true; public void Complete() {} }
}
namespace UnityEngine
{
    public class Object { public static void DestroyImmediate(object o) {} public static void Destroy(object o) {} }
    public class Renderer {}
    public enum MeshTopology { Triangles }
    public class Mesh {
        public int vertexCount = 3, subMeshCount = 1;
        public MeshTopology GetTopology(int i) => MeshTopology.Triangles;
        public int GetIndexCount(int i) => 3;
    }
    public class MeshFilter { public Mesh sharedMesh = new(); }
    public class MeshRenderer {
        public bool enabled = true;
        public object sharedMaterial = new();
        public bool TryGetComponent(out MeshFilter filter) { filter = new(); return true; }
    }
    public class MeshCollider : MeshFilter { public GameObject gameObject = new(); public bool enabled = true, isTrigger; }
    public class WorldRegionRoot { public string regionId = "test"; public double anchorX, anchorY; }
    public class Collider {}
    public class GameObject
    {
        public bool Ready, activeInHierarchy = true;
        public T[] GetComponentsInChildren<T>(bool inactive) where T : new() => new[] { new T() };
        public WorldRegionRoot Root = new();
        public T GetComponent<T>() where T : class => Root as T;
        public void SetActive(bool active) {}
        public T GetComponentInChildren<T>(bool inactive) where T : class, new() => Ready ? new T() : null;
    }
    static class Debug
    {
        public static void LogWarning(string s) {}
        public static void LogException(Exception e) => throw e;
        public static void Log(string s) {}
    }
    static class Application { public static bool isPlaying => true; public static string streamingAssetsPath => "."; }
    static class Time { public static float realtimeSinceStartup => 0; }
}

partial class Probe : UnityEngine.Object
{
    public static bool? KtlOverride = true;
    static string KtlRootOverride = ".";
    static byte[] KtlExpectedLibrarySha256;
    static Func<string, byte[], GameObject> KtlRootFactory;
    static Func<string, byte[], IEnumerator<GameObject>> KtlStages;
    class Tile
    {
        public IEnumerator<GameObject> ktlStages;
        public bool ktl, ktlFailed;
        public string ktlFailureReason;
        public int ktlTransientAttempts;
        public float ktlRetryAt;
        public int index = 0;
        public float loadStart;
        public Task<byte[]> ktlRead;
        public CancellationTokenSource ktlCancel;
    }
    enum TileState { Unloaded, Loading, Ready }
    static class Policy
    {
        public static TileState StateOf(int i) => TileState.Loading;
        public static int ResidentCount() => 0;
    }
    static class Graph
    {
        public static readonly Region[] Tiles = { new Region() };
    }
    class Region { public double anchorX, anchorY; public string id = "test"; }
    class LoadPhaseTrace { public enum Outcome { Cancelled } }
    void FinishTrace(Tile t, LoadPhaseTrace.Outcome o) {}
    Tile[] m_Tiles = { new Tile() };
    int Activated, Missing, LoadCount;
    float LastLoadMs;
    void MarkMissing(int i, bool transient = false, bool keepAvailable = false) => Missing++;

    static void Check(bool ok)
    {
        if (!ok) throw new Exception("KTL assertion failed");
    }

    void Load(byte[] data, bool success)
    {
        var t = m_Tiles[0] = new Tile();
        File.WriteAllBytes("test.ktl", data);
        Publication = new Game.World.Streaming.KtlFrame(() => 0);
        StartKtlLoad(t, "test");
        Check(SpinWait.SpinUntil(() => t.ktlRead.IsCompleted, 5000));
        ProgressKtlLoads();
        ProgressKtlLoads();
        Check(Missing == (success ? 0 : 1) && Activated == (success ? 1 : 0));
        Check(t.ktlFailed != success && t.ktlRead == null);
        Missing = Activated = 0;
    }

    static void Provider(string id)
    {
        var library = new byte[150000];
        library[^1] = 123;
        File.WriteAllBytes("lib", library);
        string sha = Convert.ToHexString(SHA256.HashData(library));
        int calls = 0, failures = 0;
        using var provider = new KtlProvider((name, tile, read, hash) =>
        {
            var tail = new byte[1];
            read(library.Length - 1, tail, default);
            Check(tail[0] == 123 && name == "b");
            calls++;
            return null;
        }, 65536, 1L << 33);
        provider.Load("a", "tile", "lib", sha, id);
        provider.Load("b", "tile", "lib", sha, id);
        provider.Unload("a");
        provider.Load("bad", "tile", "lib", new string('0', 64), id);
        Check(SpinWait.SpinUntil(() =>
        {
            provider.Pump((name, error) =>
            {
                Check(name == "bad" ? error is InvalidDataException : error is InvalidOperationException);
                failures++;
            });
            return provider.ResidentRequests == 0;
        }, 5000));
        Check(calls == 1 && failures == 2 && provider.LibraryCount == 0);
        provider.Load("cancel", "tile", "lib", sha, id);
        provider.Unload("cancel");
        provider.Load("reload", "tile", "lib", sha, id);
        provider.Dispose();
        Check(provider.LibraryCount == 0);
    }

    static void Main(string[] args)
    {
        if (args[0] == "off") { Check(!KtlEnabled && !KtlTileAvailable("test")); return; }
        if (args[0] == "on" || args[0] == "bad")
        {
            Check(KtlEnabled && KtlTileAvailable("test") && !KtlTileAvailable("unknown"));
            var stream = new Probe();
            var bytes = File.ReadAllBytes("package/test.ktl");
            if (args[0] == "on") stream.Load(bytes, false); // missing adapter
            KtlRootFactory = (_, _) => new GameObject { Ready = true };
            stream.Load(bytes, args[0] == "on");
            return;
        }
        if (args[0] == "player") { Check(!KtlEnabled); return; }
        var hash = KtlExpectedLibrarySha256 = Convert.FromHexString(args[1]);
        var data = File.ReadAllBytes("tile");
        if (args[0] != "guards")
        {
            if (args[0] == "1")
            {
                try { KtlReader.ReadTile("tile", hash, default); throw new Exception(); }
                catch (InvalidDataException) {}
            }
            var tile = new KtlReader.Tile(data, uint.Parse(args[0]), 1, hash);
            using var output = new BinaryWriter(File.Create("sections"));
            for (int i = 0; i < tile.Info.SectionCount; i++)
            {
                var s = tile[i];
                var bytes = new byte[s.RawBytes];
                tile.Read(i, bytes);
                output.Write(s.Type); output.Write(s.Version); output.Write(0L);
                output.Write(s.RawBytes); output.Write(s.Count); output.Write(0);
                output.Write(bytes);
            }
            return;
        }
        File.WriteAllText("manifest.json", System.Text.Json.JsonSerializer.Serialize(new {
            schema = 2, generator = 2, library = 1, library_sha256 = KtlCatalog.Library,
            tiles = new { test = new { tile = "test", generator = 2, bytes = data.Length, sha256 = Convert.ToHexString(SHA256.HashData(data)) } }
        }));
        var probe = new Probe();
        probe.Load(data, false);
        KtlRootFactory = (_, _) => null;
        probe.Load(data, false);
        KtlRootFactory = (_, _) => throw new Exception("factory");
        probe.Load(data, false);
        KtlRootFactory = (_, _) => new GameObject();
        probe.Load(data, false);
        KtlRootFactory = (_, _) => new GameObject { Ready = true, Root = new() { anchorX = 1 } };
        probe.Load(data, false);
        KtlRootFactory = (_, _) => new GameObject { Ready = true };
        probe.Load("KTL1"u8.ToArray(), false);
        probe.Load(File.ReadAllBytes("lz4"), false);
        foreach (int offset in new[] { 8, 12, 116, 149, 152, 156, 160, 167, 171, 175, 176, data.Length - 1 })
        {
            var corrupt = (byte[])data.Clone();
            corrupt[offset] ^= 0xff;
            probe.Load(corrupt, false);
        }
        probe.Load(data, true);
        using (var f = File.Create("huge")) f.SetLength((64 << 20) + 1);
        try { KtlReader.ReadTile("huge", hash, default); throw new Exception(); }
        catch (InvalidDataException) {}
        try { KtlReader.ReadTile("tile", hash, new CancellationToken(true)); throw new Exception(); }
        catch (OperationCanceledException) {}
        Provider(args[1]);
    }
}
