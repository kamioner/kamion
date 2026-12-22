using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using TileLab;
using UnityEngine;

namespace Unity.Jobs
{
    public struct JobHandle
    {
        public bool IsCompleted => true;
        public void Complete() { }
    }
}

namespace UnityEngine
{
    public struct Vector3
    {
        public float x, y, z;
        public Vector3(float x, float y, float z) { this.x = x; this.y = y; this.z = z; }
        public static Vector3 operator -(Vector3 a, Vector3 b) => new Vector3(a.x - b.x, a.y - b.y, a.z - b.z);
    }

    public class Object
    {
        public static int DestroyCount;
        public static void Destroy(object o) { if (o != null) DestroyCount++; }
        public static void DestroyImmediate(object o) { if (o != null) DestroyCount++; }
    }

    public class GameObject
    {
        public bool Active = false;
        public void SetActive(bool v) => Active = v;
    }
}

internal static class Program
{
    static readonly uint[] CrcTable = BuildCrcTable();
    static uint[] BuildCrcTable()
    {
        var t = new uint[256];
        for (uint i = 0; i < 256; i++)
        {
            uint c = i;
            for (int b = 0; b < 8; b++)
                c = (c >> 1) ^ ((c & 1) == 0 ? 0u : 0xEDB88320u);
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
        using var ms = new MemoryStream();
        int len = raw.Length;
        int nibble = Math.Min(15, len);
        ms.WriteByte((byte)(nibble << 4));
        if (len >= 15)
        {
            int rem = len - 15;
            while (rem >= 255) { ms.WriteByte(255); rem -= 255; }
            ms.WriteByte((byte)rem);
        }
        ms.Write(raw, 0, raw.Length);
        return ms.ToArray();
    }

    static byte[] MakeKtl2(byte[] libHash, (uint type, uint version, uint count, byte[] block, uint rawSize)[] sections,
        uint generator = 2, uint library = 1, bool badOffset = false, byte[] trailing = null, bool corruptCrc = false)
    {
        int headerSize = 152, entrySize = 28;
        int offset = headerSize + sections.Length * entrySize;
        var buf = new MemoryStream();
        var bw = new BinaryWriter(buf);
        bw.Write(0x324C544Bu); // KTL2
        bw.Write(2u);          // schema
        bw.Write(generator);
        bw.Write(library);
        bw.Write(92092L);      // grid_id
        bw.Write(76058700L);   // east_cm
        bw.Write(58086300L);   // north_cm
        bw.Write(13000);       // base_cm
        bw.Write(42UL);        // seed
        bw.Write(new byte[32]); // source_sha256
        bw.Write(new byte[32]); // overrides_sha256
        bw.Write(libHash);
        bw.Write((uint)sections.Length);

        int cur = offset;
        for (int i = 0; i < sections.Length; i++)
        {
            var s = sections[i];
            uint crc = Crc32(s.block) ^ (corruptCrc ? 1u : 0u);
            bw.Write(s.type);
            bw.Write(s.version);
            bw.Write((uint)(badOffset && i == 0 ? cur + 4 : cur));
            bw.Write((uint)s.block.Length);
            bw.Write(s.rawSize);
            bw.Write(s.count);
            bw.Write(crc);
            cur += s.block.Length;
        }
        foreach (var s in sections) bw.Write(s.block);
        if (trailing != null) bw.Write(trailing);
        return buf.ToArray();
    }

    static bool ExpectThrows<T>(Action a, out string msg) where T : Exception
    {
        try { a(); msg = "DID NOT THROW"; return false; }
        catch (T ex) { msg = ex.Message; return true; }
    }

    static void Log(string label, string result) => Console.WriteLine($"[{label}] {result}");

    sealed class DummyBuild : KtlProvider.IBuild
    {
        public Unity.Jobs.JobHandle Fence => default;
        public bool Disposed;
        public bool ThrowOnDispose;
        public GameObject CreateInactiveRoot() => new GameObject();
        public void Dispose()
        {
            Disposed = true;
            if (ThrowOnDispose) throw new IOException("dispose boom");
        }
    }

    static void Main()
    {
        string tmp = Path.Combine(Path.GetTempPath(), "helium-ktl-probe-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(tmp);
        try
        {
            RunCatalogAndHashChecks(tmp);
            RunKtlReaderChecks(tmp);
            RunKtlProviderChecks(tmp);
            RunKtlForestNegativeCoordCheck();
            RunKtlWaterBoundsCheck();
            RunKtlCoverCrownNegativeCoordRepro();
            RunKtlPointsRefCountRepro();
            RunTileSaveMapChecks();
            RunPrepareBlockingRepro();
            Console.WriteLine("DONE");
        }
        finally
        {
            try { Directory.Delete(tmp, true); } catch { }
        }
    }

    static void RunCatalogAndHashChecks(string tmp)
    {
        // 1. Check KtlCatalog.Library == SHA256("ktl-library-1")
        string computed = Convert.ToHexString(SHA256.HashData(Encoding.ASCII.GetBytes("ktl-library-1"))).ToLowerInvariant();
        Log("CHECK_LIBRARY_ID", $"KtlCatalog.Library==SHA256('ktl-library-1'): {KtlCatalog.Library == computed} ({computed})");

        // 2. Hex validation in KtlCatalog.Hash
        foreach (var (name, prefix) in new[] { ("SPACE_LEAD", " 1"), ("SPACE_TRAIL", "1 "), ("PLUS", "+1"), ("ZEROX", "0x"), ("NONHEX", "zz") })
        {
            try
            {
                byte[] parsed = KtlCatalog.Hash(prefix + new string('0', 62));
                Log($"BUG_CATALOG_HASH_{name}", $"KtlCatalog.Hash('{prefix}'+'0'*62) ACCEPTED -> byte[0]={parsed[0]}");
            }
            catch (Exception ex)
            {
                Log($"CHECK_CATALOG_HASH_{name}", $"rejected: {ex.GetType().Name}: {ex.Message}");
            }
        }

        // 3. KtlCatalog constructor accepts invalid sha256 and missing bytes/generator
        string catDir = Path.Combine(tmp, "cat");
        Directory.CreateDirectory(catDir);
        File.WriteAllText(Path.Combine(catDir, "manifest.json"),
            $"{{\"schema\":2,\"generator\":2,\"library\":1,\"library_sha256\":\"{KtlCatalog.Library}\",\"tiles\":{{\"t1\":{{\"tile\":\"t1\",\"sha256\":\"NOT-A-HASH\"}}}}}}");
        var cat = new KtlCatalog(catDir);
        Log("BUG_CATALOG_CTOR", $"KtlCatalog accepted sha256='NOT-A-HASH' and omitted bytes/generator; Contains('t1')={cat.Contains("t1")}");
    }

    static void RunKtlReaderChecks(string tmp)
    {
        var libHash = KtlCatalog.Hash(KtlCatalog.Library);
        var rawPayload = Encoding.ASCII.GetBytes("HELLO_WORLD_1234");
        var validBlock = Lz4Literals(rawPayload);
        var validTile = MakeKtl2(libHash, new[] { (1u, 1u, 1u, validBlock, (uint)rawPayload.Length) });

        var h = KtlReader.Validate(validTile, 2, 1, libHash);
        Log("READER_VALID", $"ok sections={h.SectionCount} rawBytes={h.RawBytes} grid={h.GridId}");

        // Empty raw payload (0 bytes) with 1-byte LZ4 block [0x00]
        var emptyBlock = new byte[] { 0x00 };
        var emptyTile = MakeKtl2(libHash, new[] { (1u, 1u, 0u, emptyBlock, 0u) });
        var hEmpty = KtlReader.Validate(emptyTile, 2, 1, libHash);
        Log("READER_EMPTY_RAW", $"ok rawBytes={hEmpty.RawBytes}");

        // Zero match distance with valid CRC32
        // token = 0x10 (1 literal, 4 match), literal = 'A', offset = 0x0000, remaining >= 12
        var badDist = new byte[] { 0x10, (byte)'A', 0x00, 0x00, 0x50, 0x61, 0x62, 0x63, 0x64, 0x65 };
        var badDistTile = MakeKtl2(libHash, new[] { (1u, 1u, 1u, badDist, 20u) });
        bool ok1 = ExpectThrows<InvalidDataException>(() => KtlReader.Validate(badDistTile, 2, 1, libHash), out var m1);
        Log("READER_ZERO_DIST", $"rejected={ok1} ({m1})");

        // Distance > produced with valid CRC32
        var overDist = new byte[] { 0x10, (byte)'A', 0x02, 0x00, 0x50, 0x61, 0x62, 0x63, 0x64, 0x65 };
        var overDistTile = MakeKtl2(libHash, new[] { (1u, 1u, 1u, overDist, 20u) });
        bool ok2 = ExpectThrows<InvalidDataException>(() => KtlReader.Validate(overDistTile, 2, 1, libHash), out var m2);
        Log("READER_OVER_DIST", $"rejected={ok2} ({m2})");

        // Truncated literal length extension (0xF0 with no extra byte)
        var truncLen = new byte[] { 0xF0 };
        var truncLenTile = MakeKtl2(libHash, new[] { (1u, 1u, 1u, truncLen, 32u) });
        bool ok3 = ExpectThrows<InvalidDataException>(() => KtlReader.Validate(truncLenTile, 2, 1, libHash), out var m3);
        Log("READER_TRUNC_LEN", $"rejected={ok3} ({m3})");

        // Trailing bytes
        var trailTile = MakeKtl2(libHash, new[] { (1u, 1u, 1u, validBlock, (uint)rawPayload.Length) }, trailing: new byte[] { 0x00 });
        bool ok4 = ExpectThrows<InvalidDataException>(() => KtlReader.Validate(trailTile, 2, 1, libHash), out var m4);
        Log("READER_TRAILING", $"rejected={ok4} ({m4})");

        // Bad section offset
        var badOffTile = MakeKtl2(libHash, new[] { (1u, 1u, 1u, validBlock, (uint)rawPayload.Length) }, badOffset: true);
        bool ok5 = ExpectThrows<InvalidDataException>(() => KtlReader.Validate(badOffTile, 2, 1, libHash), out var m5);
        Log("READER_BAD_OFFSET", $"rejected={ok5} ({m5})");

        // Unsupported section type 8
        var sec8Tile = MakeKtl2(libHash, new[] { (8u, 1u, 1u, validBlock, (uint)rawPayload.Length) });
        bool ok6 = ExpectThrows<InvalidDataException>(() => KtlReader.Validate(sec8Tile, 2, 1, libHash), out var m6);
        Log("READER_SEC8", $"rejected={ok6} ({m6})");

        // Valid CRC32 on bad LZ4 literal (< 5 last literals when rawSize >= 5)
        // 5 bytes raw, 1 lit + 4 match is blocked by MFLIMIT=12; test 1 lit + 4 match + 5 lit (= 10 bytes total, < 12)
        // Token 0x10 (1 lit 'A', match len 4, dist 1 -> 'AAAA'), then token 0x50 (5 lits 'BBBBB') => 10 bytes output
        var mflimitBlock = new byte[] { 0x10, (byte)'A', 0x01, 0x00, 0x50, (byte)'B', (byte)'B', (byte)'B', (byte)'B', (byte)'B' };
        var mflimitTile = MakeKtl2(libHash, new[] { (1u, 1u, 1u, mflimitBlock, 10u) });
        bool ok7 = ExpectThrows<InvalidDataException>(() => KtlReader.Validate(mflimitTile, 2, 1, libHash), out var m7);
        Log("READER_MFLIMIT_10B", $"rejected={ok7} ({m7})");

        // Corrupt CRC32
        var badCrcTile = MakeKtl2(libHash, new[] { (1u, 1u, 1u, validBlock, (uint)rawPayload.Length) }, corruptCrc: true);
        bool ok8 = ExpectThrows<InvalidDataException>(() => KtlReader.Validate(badCrcTile, 2, 1, libHash), out var m8);
        Log("READER_BAD_CRC", $"rejected={ok8} ({m8})");

        // Cancellation
        string tilePath = Path.Combine(tmp, "tile.ktl");
        File.WriteAllBytes(tilePath, validTile);
        bool ok9 = ExpectThrows<OperationCanceledException>(() => KtlReader.ReadTile(tilePath, libHash, new CancellationToken(true)), out var m9);
        Log("READER_CANCEL", $"rejected={ok9} ({m9})");

        // ReadTile limit
        bool ok10 = ExpectThrows<InvalidDataException>(() => KtlReader.ReadTile(tilePath, libHash, default, 16), out var m10);
        Log("READER_LIMIT", $"rejected={ok10} ({m10})");

        // ReadTile succeeds and reads back exact payload
        var loaded = KtlReader.ReadTile(tilePath, libHash, default);
        var tile = new KtlReader.Tile(loaded, 2, 1, libHash);
        var dst = new byte[tile[0].RawBytes];
        tile.Read(0, dst);
        Log("READER_ROUNDTRIP", $"match={Encoding.ASCII.GetString(dst) == "HELLO_WORLD_1234"}");
    }

    static void RunKtlProviderChecks(string tmp)
    {
        var libHash = KtlCatalog.Hash(KtlCatalog.Library);
        var rawPayload = Encoding.ASCII.GetBytes("TILE_DATA_012345");
        var validTile = MakeKtl2(libHash, new[] { (1u, 1u, 1u, Lz4Literals(rawPayload), (uint)rawPayload.Length) });
        string tilePath = Path.Combine(tmp, "prov_tile.ktl");
        File.WriteAllBytes(tilePath, validTile);

        var libBytes = new byte[128 * 1024];
        libBytes[^1] = 0x5A;
        string libPath = Path.Combine(tmp, "prov.lib");
        File.WriteAllBytes(libPath, libBytes);
        string libSha = Convert.ToHexString(SHA256.HashData(libBytes)).ToLowerInvariant();
        string tileLibId = KtlCatalog.Library;

        // 1. BUG: non-hex librarySha256 (64x 'z') accepted synchronously by Load(), fails only after reading whole file on background thread
        using (var p = new KtlProvider((id, t, read, sha) => new DummyBuild(), 1024 * 1024, 1024 * 1024))
        {
            string badHex = new string('z', 64);
            p.Load("bad-lib-sha", tilePath, libPath, badHex, tileLibId);
            Log("BUG_PROVIDER_NONHEX_LIBSHA", $"Load() did NOT throw synchronously for 64x'z'; LibraryCount={p.LibraryCount}");
            Exception got = null;
            SpinWait.SpinUntil(() => { p.Pump((_, e) => got = e); return p.ResidentRequests == 0; }, 5000);
            Log("BUG_PROVIDER_NONHEX_LIBSHA_ASYNC", $"failed asynchronously with {got?.GetType().Name}: {got?.Message}");
        }

        // 2. tileLibraryId with leading space " 1..." or "0x..."
        using (var p = new KtlProvider((id, t, read, sha) => new DummyBuild(), 1024 * 1024, 1024 * 1024))
        {
            string spacedId = " 1" + new string('0', 62);
            try
            {
                p.Load("spaced-id", tilePath, libPath, libSha, spacedId);
                Log("BUG_PROVIDER_SPACED_TILELIBID", $"Load() did NOT throw synchronously for ' 1'+'0'*62");
                Exception got = null;
                SpinWait.SpinUntil(() => { p.Pump((_, e) => got = e); return p.ResidentRequests == 0; }, 5000);
                Log("BUG_PROVIDER_SPACED_TILELIBID_ASYNC", $"failed asynchronously with {got?.GetType().Name}: {got?.Message}");
            }
            catch (Exception ex)
            {
                Log("CHECK_PROVIDER_SPACED_TILELIBID", $"rejected synchronously: {ex.GetType().Name}: {ex.Message}");
            }
        }

        // 3. Throwing Build.Dispose() still releases library reference once
        DummyBuild boom = new DummyBuild { ThrowOnDispose = true };
        var pBoom = new KtlProvider((id, t, read, sha) => boom, 1024 * 1024, 1024 * 1024);
        pBoom.Load("boom", tilePath, libPath, libSha, tileLibId);
        SpinWait.SpinUntil(() => { pBoom.Pump((_, e) => { }); return pBoom.GetRoot("boom") != null; }, 5000);
        try { pBoom.Dispose(); Log("PROVIDER_BOOM_DISPOSE", "no exception"); }
        catch (AggregateException ag)
        {
            Log("PROVIDER_BOOM_DISPOSE", $"AggregateException({ag.InnerExceptions.Count}), boom.Disposed={boom.Disposed}, LibraryCount={pBoom.LibraryCount}");
        }
    }

    static void RunKtlForestNegativeCoordCheck()
    {
        // Replicate bin helper from KtlForest.cs:62
        static int First(int bin) => (int)Math.Ceiling((bin * 9d - 2) / 4);
        static uint Mix(uint h)
        {
            unchecked { h = (h ^ (h >> 16)) * 0x7feb352d; h = (h ^ (h >> 15)) * 0x846ca68b; return h ^ (h >> 16); }
        }

        // Find a negative east where bin a = -1 places a tree inside [east, east + 1023]
        int east = -1, north = 0;
        int loopStartA = east * 4 / 9; // exact expression from KtlForest.cs:65
        var forest = new KtlForest();
        for (int row = 0; row < 1024; row++) forest.Span(row, 0, 1024, 2);
        forest.Add(0, 0, new KtlForest.Seed(0, 1f, 0f, 0f, false));
        int visited = 0;
        bool sawX0 = false;
        forest.Visit(east, north, (x, z, seed, yaw) => { visited++; if (x == -1023) sawX0 = true; });

        // Count how many trees bin a = -1 SHOULD have emitted inside x in [0, 1023]
        int missedInBinMinus1 = 0;
        for (int b = north * 4 / 9; b <= (north + 1023) * 4 / 9 + 1; b++)
        {
            uint h = Mix(unchecked((uint)(-1) * 0x9e3779b9 ^ (uint)b));
            int x = First(-1) + (int)(h % (First(0) - First(-1))) - east;
            int z = First(b) + (int)((h >> 8) % (First(b + 1) - First(b))) - north;
            if ((uint)x < 1024 && (uint)z < 1024) missedInBinMinus1++;
        }
        Log("BUG_FOREST_NEG_EAST",
            $"east={east}, east*4/9={loopStartA}, First(-1)={First(-1)}, First(0)={First(0)}, visited={visited}, sawLocalX0={sawX0}, missedFromBinMinus1={missedInBinMinus1}");
    }

    static void RunKtlWaterBoundsCheck()
    {
        var water = new KtlWater();
        water.BeginFace();
        water.Edge(0, 0, 1000, 0);
        water.Edge(1000, 0, 1000, 1000);
        water.Edge(1000, 1000, 0, 1000);
        water.Edge(0, 1000, 0, 0);
        water.EndFace();

        var vertsHigh = new[]
        {
            new Vector3(-1000, 0, 1024.04f),
            new Vector3(-990, 0, 1024.04f),
            new Vector3(-995, 0, 1020f),
        };
        var tris = new[] { 0, 1, 2 };
        bool highThrew = ExpectThrows<IndexOutOfRangeException>(() =>
            water.Build(vertsHigh, tris, new List<Vector3>(), new List<int>()), out var mh);
        Log("BUG_WATER_HI_OOB", $"z=1024.04f -> IndexOutOfRangeException={highThrew} ({mh})");

        var vertsLow = new[]
        {
            new Vector3(-1000, 0, -1032f),
            new Vector3(-990, 0, -1032f),
            new Vector3(-995, 0, -1020f),
        };
        bool lowThrew = ExpectThrows<IndexOutOfRangeException>(() =>
            water.Build(vertsLow, tris, new List<Vector3>(), new List<int>()), out var ml);
        Log("BUG_WATER_LO_OOB", $"z=-1032f -> IndexOutOfRangeException={lowThrew} ({ml})");
    }

    static void RunKtlCoverCrownNegativeCoordRepro()
    {
        // Exact formula from KtlCover.cs:148-156
        const int Repeat = 24, patch = 6;
        var sample = new int[Repeat * Repeat];
        int firstCrashX = int.MinValue, firstCrashU = 0;
        for (int x = -1; x >= -1000; x--)
        {
            uint h = unchecked((uint)(x / patch) * 73856093u ^ (uint)(0 / patch) * 19349663u);
            h ^= h >> 16;
            int u = (int)(h % Repeat) + x % patch;
            int v = (int)((h >> 8) % Repeat) + 0 % patch;
            int idx = (v % Repeat) * Repeat + u % Repeat;
            if (idx < 0 || idx >= sample.Length) { firstCrashX = x; firstCrashU = u; break; }
        }
        Log("REPRO_COVER_CROWN_NEG", $"negative x={firstCrashX} produces u={firstCrashU} -> negative array index (KtlCover.cs:153-155)");
    }

    static void RunKtlPointsRefCountRepro()
    {
        // Exact logic from KtlPoints.cs:26-48 (Atlas / ReturnTextures)
        var textures = new Dictionary<string, (object tex, int users)>();
        var borrowedA = new List<string>();
        var borrowedB = new List<string>();
        bool liveB = true;

        void Atlas(string name, List<string> borrowed, Func<object, bool> isAlive)
        {
            if (!textures.TryGetValue(name, out var entry) || !isAlive(entry.tex))
            {
                entry = (new object(), 0);
            }
            borrowed.Add(name);
            textures[name] = (entry.tex, entry.users + 1);
        }

        void ReturnTextures(List<string> borrowed, Action<object> release)
        {
            foreach (string key in borrowed)
            {
                var entry = textures[key];
                if (entry.users == 1) { textures.Remove(key); release(entry.tex); }
                else textures[key] = (entry.tex, entry.users - 1);
            }
            borrowed.Clear();
        }

        Atlas("tree_pine_0", borrowedA, _ => true);        // Tile A borrows texA (users=1)
        Atlas("tree_pine_0", borrowedB, _ => false);       // texA died externally -> overwritten with (texB, 1)
        object texB = textures["tree_pine_0"].tex;
        ReturnTextures(borrowedA, o => { if (ReferenceEquals(o, texB)) liveB = false; });
        bool bCrashed = ExpectThrows<KeyNotFoundException>(() => ReturnTextures(borrowedB, _ => { }), out var m);
        Log("REPRO_POINTS_REFCNT", $"texB_still_live_for_B={liveB}, B_ReturnTextures_threw_KeyNotFound={bCrashed} ({m})");
    }

    static void RunTileSaveMapChecks()
    {
        var seg = new TileSaveMap.Segment(1, 100,
            new TileSaveMap.Sample(0, new System.Numerics.Vector3(0, 0, 0)),
            new TileSaveMap.Sample(1000, new System.Numerics.Vector3(10, 0, 0)));
        var map = new TileSaveMap(1, "hash1", new[] { seg }, 1, 0);
        var res = map.Restore(new TileSaveMap.Anchor(1, "hash1", 1, 500), map, out var resolved, out var pos, out var fwd);
        Log("SAVEMAP_EXACT", $"result={res} pos=({pos.X:F1},{pos.Y:F1},{pos.Z:F1})");
    }

    static void RunPrepareBlockingRepro()
    {
        // Exact pattern from KtlRoot.cs:297-318
        var releaseWorker = new ManualResetEventSlim(false);
        var sw = Stopwatch.StartNew();
        IEnumerable<int> Prepare(Action work)
        {
            var pending = Task.Run(work);
            try { while (!pending.IsCompleted) yield return 0; }
            finally { pending.GetAwaiter().GetResult(); }
        }
        using var en = Prepare(() => { Thread.Sleep(150); releaseWorker.Set(); }).GetEnumerator();
        en.MoveNext(); // kick off worker, yield immediately
        long beforeDispose = sw.ElapsedMilliseconds;
        en.Dispose();  // simulates tile unload / cancel during publication
        long afterDispose = sw.ElapsedMilliseconds;
        Log("REPRO_PREPARE_BLOCK", $"Dispose() blocked caller thread for {afterDispose - beforeDispose} ms (KtlFrame.LimitMs = 4 ms)");
    }
}
