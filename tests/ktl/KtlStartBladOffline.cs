using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using TileLab;
using UnityEngine;

namespace UnityEngine
{
    public class Object
    {
        public static void DestroyImmediate(object o) {}
        public static void Destroy(object o) {}
    }
    public enum MeshTopology { Triangles }
    public class Mesh
    {
        public int vertexCount = 3, subMeshCount = 1;
        public MeshTopology GetTopology(int i) => MeshTopology.Triangles;
        public int GetIndexCount(int i) => 3;
    }
    public class MeshFilter { public Mesh sharedMesh = new(); }
    public class MeshRenderer
    {
        public bool enabled = true;
        public object sharedMaterial = new();
        public bool TryGetComponent(out MeshFilter filter) { filter = new(); return true; }
    }
    public class MeshCollider : MeshFilter
    {
        public GameObject gameObject = new();
        public bool enabled = true, isTrigger;
    }
    public class WorldRegionRoot
    {
        public string regionId = "test";
        public double anchorX, anchorY;
    }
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
        public static readonly List<string> Logs = new();
        public static readonly List<string> Warnings = new();
        public static void Clear() { Logs.Clear(); Warnings.Clear(); }
        public static void LogWarning(string s) => Warnings.Add(s);
        public static void LogException(Exception e) => throw e;
        public static void Log(string s) => Logs.Add(s);
    }
    static class Application
    {
        public static bool isPlaying => true;
        public static string streamingAssetsPath => ".";
    }
    static class Time
    {
        public static float realtimeSinceStartup;
    }
}

partial class Probe : UnityEngine.Object
{
    public static bool? KtlOverride;
    static string KtlRootOverride;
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
        public int index;
        public float loadStart;
        public Task<byte[]> ktlRead;
        public CancellationTokenSource ktlCancel;
    }

    enum TileState { Unloaded, Loading, Ready }

    static class Policy
    {
        public static TileState Current = TileState.Loading;
        public static TileState StateOf(int i) => Current;
        public static int ResidentCount() => 0;
    }

    static class Graph
    {
        public static readonly Region[] Tiles = { new Region() };
    }

    class Region
    {
        public double anchorX, anchorY;
        public string id = "test";
    }

    class LoadPhaseTrace
    {
        public enum Outcome { Cancelled }
    }

    void FinishTrace(Tile t, LoadPhaseTrace.Outcome o) {}

    Tile[] m_Tiles = { new Tile() };
    int Activated, Missing, Unavailable, LoadCount;
    float LastLoadMs;

    void MarkMissing(int i, bool transient = false, bool keepAvailable = false)
    {
        Missing++;
        Policy.Current = TileState.Unloaded;
        if (!transient || !keepAvailable)
            Unavailable++;
    }

    static int Passed;

    static void Check(bool ok, string message)
    {
        if (!ok) throw new Exception("FAIL: " + message);
    }

    static void Pass(string name)
    {
        Passed++;
        Console.WriteLine("PASS: " + name);
    }

    static readonly uint[] CrcTable = BuildCrcTable();
    static uint[] BuildCrcTable()
    {
        var t = new uint[256];
        for (uint i = 0; i < 256; i++)
        {
            uint c = i;
            for (int b = 0; b < 8; b++) c = (c >> 1) ^ ((c & 1) == 0 ? 0u : 0xEDB88320u);
            t[i] = c;
        }
        return t;
    }

    static uint Crc32(ReadOnlySpan<byte> data)
    {
        uint crc = uint.MaxValue;
        foreach (byte b in data) crc = CrcTable[(crc ^ b) & 255] ^ (crc >> 8);
        return ~crc;
    }

    static byte[] Lz4Literals(byte[] raw)
    {
        // Valid raw LZ4 block consisting solely of literals (no size prefix).
        using var ms = new MemoryStream();
        if (raw.Length < 15)
        {
            ms.WriteByte((byte)(raw.Length << 4));
        }
        else
        {
            ms.WriteByte(0xF0);
            int rem = raw.Length - 15;
            while (rem >= 255) { ms.WriteByte(255); rem -= 255; }
            ms.WriteByte((byte)rem);
        }
        ms.Write(raw, 0, raw.Length);
        return ms.ToArray();
    }

    static byte[] BuildKtl2Tile(byte[] libHash, byte[] payload, uint generator = 2, uint library = 1, uint sectionType = 1, uint count = 1)
    {
        byte[] stored = Lz4Literals(payload);
        uint crc = Crc32(stored);
        const int headerSize = 152, entrySize = 28;
        int offset = headerSize + entrySize;
        var buf = new byte[offset + stored.Length];
        var span = buf.AsSpan();
        BinaryPrimitives.WriteUInt32LittleEndian(span.Slice(0), 0x324C544B); // "KTL2"
        BinaryPrimitives.WriteUInt32LittleEndian(span.Slice(4), 2);          // schema
        BinaryPrimitives.WriteUInt32LittleEndian(span.Slice(8), generator);
        BinaryPrimitives.WriteUInt32LittleEndian(span.Slice(12), library);
        BinaryPrimitives.WriteInt64LittleEndian(span.Slice(16), 1);          // grid_id
        BinaryPrimitives.WriteInt64LittleEndian(span.Slice(24), 0);          // east_cm
        BinaryPrimitives.WriteInt64LittleEndian(span.Slice(32), 0);          // north_cm
        BinaryPrimitives.WriteInt32LittleEndian(span.Slice(40), 0);          // base_evrf_cm
        BinaryPrimitives.WriteUInt64LittleEndian(span.Slice(44), 42);        // seed
        libHash.CopyTo(span.Slice(116, 32));
        BinaryPrimitives.WriteUInt32LittleEndian(span.Slice(148), 1);        // section_count
        // directory entry
        BinaryPrimitives.WriteUInt32LittleEndian(span.Slice(headerSize + 0), sectionType);
        BinaryPrimitives.WriteUInt32LittleEndian(span.Slice(headerSize + 4), 1);
        BinaryPrimitives.WriteUInt32LittleEndian(span.Slice(headerSize + 8), (uint)offset);
        BinaryPrimitives.WriteUInt32LittleEndian(span.Slice(headerSize + 12), (uint)stored.Length);
        BinaryPrimitives.WriteUInt32LittleEndian(span.Slice(headerSize + 16), (uint)payload.Length);
        BinaryPrimitives.WriteUInt32LittleEndian(span.Slice(headerSize + 20), count);
        BinaryPrimitives.WriteUInt32LittleEndian(span.Slice(headerSize + 24), crc);
        stored.CopyTo(span.Slice(offset));
        return buf;
    }

    static string Hex(byte[] data) => Convert.ToHexString(data).ToLowerInvariant();

    static void ResetLaunchState()
    {
        s_KtlLaunch = null;
        s_KtlDirLaunch = null;
#if UNITY_STANDALONE_WIN && KAMION_EXPERIMENTAL_KTL && !UNITY_EDITOR
        s_KtlPackage = null;
#endif
    }

    void RunAttempt(Tile t)
    {
        Policy.Current = TileState.Loading;
        Publication = new Game.World.Streaming.KtlFrame(() => 0);
        StartKtlLoad(t, "test");
        if (t.ktlRead != null)
        {
            Check(SpinWait.SpinUntil(() => t.ktlRead.IsCompleted, 5000), "read task timed out");
            ProgressKtlLoads();
        }
    }

    static void Main(string[] args)
    {
        string mode = args.Length > 0 ? args[0] : "experiment";
        string dir = args.Length > 1 ? args[1] : ".";
        Directory.CreateDirectory(dir);
        byte[] lib = SHA256.HashData(Encoding.ASCII.GetBytes("ktl-library-1"));
        string libHex = Hex(lib);
        KtlExpectedLibrarySha256 = lib;

        if (mode == "player")
        {
            Check(!KtlEnabled && !KtlTileAvailable("test"), "Player config must ignore -ktl 1");
            Pass("player-ignores-ktl");
            Console.WriteLine($"ALL PASS ({Passed})");
            return;
        }

        if (mode == "off")
        {
            Check(!KtlEnabled && !KtlTileAvailable("test"), "Missing or -ktl 0 must disable KTL");
            Pass("disabled-without-ktl-1");
            Console.WriteLine($"ALL PASS ({Passed})");
            return;
        }

        if (mode == "bad-manifests")
        {
            byte[] good = BuildKtl2Tile(lib, Encoding.ASCII.GetBytes("roadroadroadroad"));
            string goodSha = Hex(SHA256.HashData(good));
            var goodRow = new Dictionary<string, object>
            {
                ["tile"] = "test", ["generator"] = 2, ["bytes"] = good.Length, ["sha256"] = goodSha
            };
            File.WriteAllBytes(Path.Combine(dir, "test.ktl"), good);
            string manifestPath = Path.Combine(dir, "manifest.json");

            var cases = new List<(string name, Action write)>
            {
                ("missing", () => { if (File.Exists(manifestPath)) File.Delete(manifestPath); }),
                ("malformed-json", () => File.WriteAllText(manifestPath, "{")),
                ("schema-1", () => WriteManifest(manifestPath, 1, 2, 1, libHex, new() { ["test"] = goodRow })),
                ("generator-1", () => WriteManifest(manifestPath, 2, 1, 1, libHex, new() { ["test"] = goodRow })),
                ("library-2", () => WriteManifest(manifestPath, 2, 2, 2, libHex, new() { ["test"] = goodRow })),
                ("wrong-library-sha", () => WriteManifest(manifestPath, 2, 2, 1, new string('0', 64), new() { ["test"] = goodRow })),
                ("empty-tiles", () => WriteManifest(manifestPath, 2, 2, 1, libHex, new())),
                ("key-mismatch", () => WriteManifest(manifestPath, 2, 2, 1, libHex, new() { ["other"] = goodRow })),
                ("null-entry", () => WriteManifest(manifestPath, 2, 2, 1, libHex, new() { ["test"] = null })),
                ("entry-generator-1", () => WriteManifest(manifestPath, 2, 2, 1, libHex, new() { ["test"] = CopyWith(goodRow, "generator", 1) })),
                ("entry-bytes-zero", () => WriteManifest(manifestPath, 2, 2, 1, libHex, new() { ["test"] = CopyWith(goodRow, "bytes", 0) })),
                ("entry-bytes-over-64mb", () => WriteManifest(manifestPath, 2, 2, 1, libHex, new() { ["test"] = CopyWith(goodRow, "bytes", (64 << 20) + 1) })),
                ("entry-sha-short", () => WriteManifest(manifestPath, 2, 2, 1, libHex, new() { ["test"] = CopyWith(goodRow, "sha256", "abcd") })),
                ("entry-sha-nonhex", () => WriteManifest(manifestPath, 2, 2, 1, libHex, new() { ["test"] = CopyWith(goodRow, "sha256", new string('z', 64)) })),
                ("invalid-filename-char", () => {
                    var badRow = CopyWith(goodRow, "tile", "bad*id");
                    WriteManifest(manifestPath, 2, 2, 1, libHex, new() { ["bad*id"] = badRow });
                }),
                ("oversized-manifest", () => {
                    using var f = File.Create(manifestPath);
                    f.SetLength((16 << 20) + 1);
                }),
            };

            foreach (var (name, write) in cases)
            {
                write();
                ResetLaunchState();
                Debug.Clear();
                Check(!KtlEnabled, $"manifest '{name}' must reject KTL");
                Check(Debug.Warnings.Exists(w => w.Contains("KTL manifest rejected:")),
                    $"manifest '{name}' must log rejection warning");
                Pass("manifest-reject-" + name);
            }
            Console.WriteLine($"ALL PASS ({Passed})");
            return;
        }

        // Full Windows KtlPackage runtime tests (points 4, 13, 18)
        byte[] payload = Encoding.ASCII.GetBytes("road" + new string('x', 500));
        byte[] valid = BuildKtl2Tile(lib, payload);
        string validSha = Hex(SHA256.HashData(valid));
        string ktlPath = Path.Combine(dir, "test.ktl");
        string manifestFile = Path.Combine(dir, "manifest.json");
        File.WriteAllBytes(ktlPath, valid);
        WriteManifest(manifestFile, 2, 2, 1, libHex, new()
        {
            ["test"] = new Dictionary<string, object>
            {
                ["tile"] = "test", ["generator"] = 2, ["bytes"] = valid.Length, ["sha256"] = validSha
            }
        });

        ResetLaunchState();
        Debug.Clear();
        Check(KtlEnabled && KtlTileAvailable("test") && !KtlTileAvailable("unknown"), "KTL must enable with valid manifest");
        Check(Debug.Logs.Exists(l => l.Contains("[STREAM] KTL enabled") && l.Contains("manifest=1") && l.Contains("tiles=[test]")),
            "KTL enabled log must list manifest count and tiles");
        Pass("ktl-enabled-manifest-log");

#if UNITY_STANDALONE_WIN && KAMION_EXPERIMENTAL_KTL && !UNITY_EDITOR
        // Point 18: direct KtlPackage.Read cancellation test
        var pkg = KtlPackage.Open(dir);
        Check(pkg.Count == 1 && pkg.TileIds()[0] == "test", "KtlPackage Count/TileIds mismatch");
        bool canceled = false;
        try { pkg.Read("test", ktlPath, new CancellationToken(true)); }
        catch (OperationCanceledException) { canceled = true; }
        Check(canceled, "KtlPackage.Read must honor CancellationToken");
        Pass("ktlpackage-read-cancellation");
#endif

        // Point 18: mid-load retirement cancels cleanly without activating or marking unavailable
        {
            var probe = new Probe();
            var t = probe.m_Tiles[0] = new Tile();
            Policy.Current = TileState.Loading;
            KtlRootFactory = (_, _) => new GameObject { Ready = true };
            probe.Publication = new Game.World.Streaming.KtlFrame(() => 0);
            probe.StartKtlLoad(t, "test");
            Check(t.ktlRead != null, "expected background read");
            Policy.Current = TileState.Unloaded; // retire before completion
            probe.ProgressKtlLoads();
            Check(t.ktlRead == null && probe.Activated == 0 && probe.Unavailable == 0 && !t.ktlFailed,
                "retired load must cancel cleanly without activating or marking unavailable");
            Pass("mid-load-retire-cancels-cleanly");
        }

        // Point 4 & 18: valid load activates and logs active KTL tile IDs
        {
            var probe = new Probe();
            var t = probe.m_Tiles[0] = new Tile();
            KtlRootFactory = (_, _) => new GameObject { Ready = true };
            Debug.Clear();
            probe.RunAttempt(t);
            Check(probe.Activated == 1 && probe.Missing == 0 && probe.Unavailable == 0 && !t.ktlFailed,
                "valid KTL load must activate");
            Policy.Current = TileState.Ready;
            probe.LogKtlActivated(0);
            Check(Debug.Logs.Exists(l => l.Contains("[STREAM] ktl active test active=[test]")),
                "activation log must name active KTL tile IDs");
            Pass("ktl-activation-logs-active-tile-ids");
        }

        // Point 13: transient IOException (file locked with FileShare.None) allows retry, keeps seam closed, shows true cause
        {
            var probe = new Probe();
            var t = probe.m_Tiles[0] = new Tile();
            KtlRootFactory = (_, _) => new GameObject { Ready = true };
            Time.realtimeSinceStartup = 10f;
            Debug.Clear();
            using (var locker = new FileStream(ktlPath, FileMode.Open, FileAccess.Read, FileShare.None))
            {
                probe.RunAttempt(t);
            }
            Check(probe.Activated == 0 && probe.Missing == 1 && probe.Unavailable == 0 && !t.ktlFailed && t.ktlTransientAttempts == 1,
                "transient IOException must stay closed yet retryable");
            Check(Debug.Warnings.Exists(w => w.Contains("IOException") && w.Contains("retry allowed, seam stays closed") && !w.Contains("CRC/hash")),
                "transient warning must report true IOException cause");

            // Backoff active: calling StartKtlLoad before retryAt must not hit disk or bump LoadCount
            int loadsBefore = probe.LoadCount;
            Time.realtimeSinceStartup = 10.5f;
            probe.StartKtlLoad(t, "test");
            Check(probe.LoadCount == loadsBefore && probe.Unavailable == 0 && t.ktlRead == null,
                "backoff must suppress premature retry while keeping tile available");

            // After lock released & backoff elapsed, retry succeeds
            Time.realtimeSinceStartup = 12f;
            probe.Missing = probe.Unavailable = probe.Activated = 0;
            Debug.Clear();
            probe.RunAttempt(t);
            Check(probe.Activated == 1 && probe.Missing == 0 && probe.Unavailable == 0 && !t.ktlFailed,
                "retry after transient IOException must succeed");
            Pass("transient-io-retry-and-recover");
        }

        // Point 13: exhausted transient IOException retries (3/3) become permanent with real reason
        {
            var probe = new Probe();
            var t = probe.m_Tiles[0] = new Tile();
            KtlRootFactory = (_, _) => new GameObject { Ready = true };
            Time.realtimeSinceStartup = 20f;
            Debug.Clear();
            using (var locker = new FileStream(ktlPath, FileMode.Open, FileAccess.Read, FileShare.None))
            {
                for (int attempt = 1; attempt <= 4; attempt++)
                {
                    Time.realtimeSinceStartup = 20f + attempt * 2f;
                    probe.Missing = probe.Unavailable = 0;
                    probe.RunAttempt(t);
                    if (attempt <= 3)
                        Check(!t.ktlFailed && probe.Unavailable == 0, $"attempt {attempt} should still be retryable");
                    else
                        Check(t.ktlFailed && probe.Unavailable == 1, "4th transient error must exhaust retries");
                }
            }
            Check(Debug.Warnings.Exists(w => w.Contains("exhausted 3/3 attempts") && w.Contains("IOException")),
                "exhaustion log must name IOException and 3/3 attempts");
            Debug.Clear();
            probe.StartKtlLoad(t, "test");
            Check(Debug.Warnings.Exists(w => w.Contains("previous error (IOException:") && !w.Contains("CRC/hash")),
                "blocked retry must log real IOException cause, not CRC/hash");
            Pass("transient-io-exhaustion-permanent");
        }

        // Point 13: non-CRC/hash permanent factory error reports REAL cause on repeat call (not CRC/hash)
        {
            var probe = new Probe();
            var t = probe.m_Tiles[0] = new Tile();
            KtlRootFactory = (_, _) => throw new Exception("factory boom");
            Debug.Clear();
            probe.RunAttempt(t);
            Check(t.ktlFailed && probe.Unavailable == 1 && probe.Activated == 0, "factory error must fail permanently");
            Debug.Clear();
            probe.StartKtlLoad(t, "test");
            Check(Debug.Warnings.Exists(w => w.Contains("previous error (Exception: factory boom)") && !w.Contains("CRC/hash")),
                "repeat call must report real factory error, not CRC/hash");
            Pass("factory-error-reports-real-cause");
        }

        // Point 13: IOException inside factory (NOT read phase!) must NOT be retried as transient read error
        {
            var probe = new Probe();
            var t = probe.m_Tiles[0] = new Tile();
            KtlRootFactory = (_, _) => throw new IOException("factory disk fault");
            Debug.Clear();
            probe.RunAttempt(t);
            Check(t.ktlFailed && probe.Unavailable == 1 && t.ktlTransientAttempts == 0,
                "IOException outside read phase must fail permanently");
            Pass("factory-ioexception-not-retried");
        }

        // Point 13: corrupt files & missing file remain permanently rejected on KtlPackage path
        {
            var corruptCases = new List<(string name, Action mutate, string expect)>
            {
                ("bad-crc32", () => {
                    var b = (byte[])valid.Clone();
                    b[^1] ^= 0xFF;
                    File.WriteAllBytes(ktlPath, b);
                    WriteManifest(manifestFile, 2, 2, 1, libHex, new() { ["test"] = new Dictionary<string, object> { ["tile"] = "test", ["generator"] = 2, ["bytes"] = b.Length, ["sha256"] = Hex(SHA256.HashData(b)) } });
                }, "CRC32"),
                ("bad-sha256", () => {
                    File.WriteAllBytes(ktlPath, valid);
                    WriteManifest(manifestFile, 2, 2, 1, libHex, new() { ["test"] = new Dictionary<string, object> { ["tile"] = "test", ["generator"] = 2, ["bytes"] = valid.Length, ["sha256"] = new string('0', 64) } });
                }, "manifest mismatch"),
                ("wrong-bytes-over", () => {
                    File.WriteAllBytes(ktlPath, valid);
                    WriteManifest(manifestFile, 2, 2, 1, libHex, new() { ["test"] = new Dictionary<string, object> { ["tile"] = "test", ["generator"] = 2, ["bytes"] = valid.Length + 1, ["sha256"] = validSha } });
                }, "manifest mismatch"),
                ("wrong-bytes-under", () => {
                    File.WriteAllBytes(ktlPath, valid);
                    WriteManifest(manifestFile, 2, 2, 1, libHex, new() { ["test"] = new Dictionary<string, object> { ["tile"] = "test", ["generator"] = 2, ["bytes"] = valid.Length - 1, ["sha256"] = validSha } });
                }, "file length"),
                ("truncated-eof", () => {
                    var trunc = valid[..100];
                    File.WriteAllBytes(ktlPath, trunc);
                    WriteManifest(manifestFile, 2, 2, 1, libHex, new() { ["test"] = new Dictionary<string, object> { ["tile"] = "test", ["generator"] = 2, ["bytes"] = trunc.Length, ["sha256"] = Hex(SHA256.HashData(trunc)) } });
                }, "InvalidDataException"),
                ("bad-lz4", () => {
                    var b = (byte[])valid.Clone();
                    int start = BinaryPrimitives.ReadInt32LittleEndian(b.AsSpan(152 + 8));
                    int stored = BinaryPrimitives.ReadInt32LittleEndian(b.AsSpan(152 + 12));
                    Array.Clear(b, start, stored);
                    BinaryPrimitives.WriteUInt32LittleEndian(b.AsSpan(152 + 24), Crc32(b.AsSpan(start, stored)));
                    File.WriteAllBytes(ktlPath, b);
                    WriteManifest(manifestFile, 2, 2, 1, libHex, new() { ["test"] = new Dictionary<string, object> { ["tile"] = "test", ["generator"] = 2, ["bytes"] = b.Length, ["sha256"] = Hex(SHA256.HashData(b)) } });
                }, "LZ4"),
                ("missing-file", () => {
                    if (File.Exists(ktlPath)) File.Delete(ktlPath);
                    WriteManifest(manifestFile, 2, 2, 1, libHex, new() { ["test"] = new Dictionary<string, object> { ["tile"] = "test", ["generator"] = 2, ["bytes"] = valid.Length, ["sha256"] = validSha } });
                }, "FileNotFoundException"),
            };

            foreach (var (name, mutate, expect) in corruptCases)
            {
                mutate();
                ResetLaunchState();
                Check(KtlEnabled, $"reopen manifest for {name}");
                var probe = new Probe();
                var t = probe.m_Tiles[0] = new Tile();
                KtlRootFactory = (_, _) => new GameObject { Ready = true };
                Debug.Clear();
                probe.RunAttempt(t);
                Check(t.ktlFailed && probe.Unavailable == 1 && probe.Activated == 0 && t.ktlTransientAttempts == 0,
                    $"corrupt case '{name}' must fail permanently without retry");
                Check(Debug.Warnings.Exists(w => w.Contains(expect)),
                    $"corrupt case '{name}' must report '{expect}', got: {string.Join(" | ", Debug.Warnings)}");
                Pass("corrupt-rejected-" + name);
            }
        }

        Console.WriteLine($"ALL PASS ({Passed})");
    }

    static Dictionary<string, object> CopyWith(Dictionary<string, object> src, string key, object value)
    {
        var copy = new Dictionary<string, object>(src);
        copy[key] = value;
        return copy;
    }

    static void WriteManifest(string path, int schema, int generator, int library, string librarySha, Dictionary<string, object> tiles)
    {
        var doc = new Dictionary<string, object>
        {
            ["schema"] = schema,
            ["generator"] = generator,
            ["library"] = library,
            ["library_sha256"] = librarySha,
            ["tiles"] = tiles
        };
        File.WriteAllText(path, JsonSerializer.Serialize(doc));
    }
}
