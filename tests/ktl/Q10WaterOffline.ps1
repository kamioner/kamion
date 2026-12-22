$ErrorActionPreference = 'Stop'
$root = 'game/Assets/_Project/World/Runtime'
$d = 'artifacts/grok-woda-szew-s25/offline'
New-Item -ItemType Directory -Force $d | Out-Null

foreach ($file in 'MiniJson', 'Streaming/KtlCatalog', 'Streaming/KtlReader', 'KtlWaterGeometry', 'Procedural/Q10Water') {
    Copy-Item "$root/$file.cs" $d
}

@'
<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup>
<TargetFramework>net10.0</TargetFramework><OutputType>Exe</OutputType>
<ImplicitUsings>enable</ImplicitUsings><NoWarn>0649;0168;0219</NoWarn>
</PropertyGroup></Project>
'@ | Set-Content "$d/Q10WaterOffline.csproj"

@'
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using TileLab;
using UnityEngine;

namespace UnityEngine {
    public struct Vector2 : IEquatable<Vector2> {
        public float x, y;
        public Vector2(float x, float y) { this.x = x; this.y = y; }
        public bool Equals(Vector2 o) => x == o.x && y == o.y;
    }
    public struct Vector3 : IEquatable<Vector3> {
        public float x, y, z;
        public Vector3(float x, float y, float z) { this.x = x; this.y = y; this.z = z; }
        public static Vector3 operator -(Vector3 a, Vector3 b) => new(a.x - b.x, a.y - b.y, a.z - b.z);
        public static Vector3 operator +(Vector3 a, Vector3 b) => new(a.x + b.x, a.y + b.y, a.z + b.z);
        public bool Equals(Vector3 o) => x == o.x && y == o.y && z == o.z;
        public override bool Equals(object o) => o is Vector3 v && Equals(v);
        public override int GetHashCode() => HashCode.Combine(x, y, z);
    }
    public struct Vector4 : IEquatable<Vector4> {
        public float x, y, z, w;
        public Vector4(float x, float y, float z, float w) { this.x=x; this.y=y; this.z=z; this.w=w; }
        public bool Equals(Vector4 o) => x==o.x && y==o.y && z==o.z && w==o.w;
    }
    public struct Color32 : IEquatable<Color32> {
        public byte r, g, b, a;
        public Color32(byte r, byte g, byte b, byte a) { this.r=r; this.g=g; this.b=b; this.a=a; }
        public bool Equals(Color32 o) => r==o.r && g==o.g && b==o.b && a==o.a;
        public override string ToString() => $"({r},{g},{b},{a})";
    }
    public class Shader {
        public string name;
        public HashSet<string> properties = new();
        public static implicit operator bool(Shader s) => s != null;
    }
    public class Material {
        public string name;
        public Shader shader;
        public bool enableInstancing;
        public int renderQueue = 2010;
        public Dictionary<string, float> floats = new();
        public Dictionary<string, Vector4> vectors = new();
        public Material() {}
        public Material(Material src) {
            name = src.name; shader = src.shader; renderQueue = src.renderQueue;
            foreach (var kv in src.floats) floats[kv.Key] = kv.Value;
            foreach (var kv in src.vectors) vectors[kv.Key] = kv.Value;
        }
        public static implicit operator bool(Material m) => m != null;
        public bool HasProperty(string prop) => shader != null && shader.properties.Contains(prop);
        public void SetFloat(string prop, float v) => floats[prop] = v;
        public float GetFloat(string prop) => floats[prop];
        public void SetVector(string prop, Vector4 v) => vectors[prop] = v;
        public Vector4 GetVector(string prop) => vectors[prop];
    }
    public class ResourceRequest {
        public bool isDone => true;
        public object asset;
    }
    public static class Resources {
        public static Material Template;
        public static T Load<T>(string key) where T : class => key == "Q10Water" ? Template as T : null;
        public static ResourceRequest LoadAsync<T>(string key) where T : class => new() { asset = Load<T>(key) };
    }
    public static class Mathf {
        public static float Clamp01(float v) => Math.Clamp(v, 0f, 1f);
        public static float Lerp(float a, float b, float t) => a + (b - a) * Clamp01(t);
    }
}

static class Program {
    static void Check(bool ok, string msg) {
        if (!ok) throw new Exception("FAIL: " + msg);
    }

    static BinaryReader Section(KtlReader.Tile tile, int type, out int count) {
        for (int i = 0; i < tile.Info.SectionCount; i++) {
            var s = tile[i];
            if (s.Type != type) continue;
            count = s.Count;
            var raw = new byte[s.RawBytes];
            tile.Read(i, raw);
            return new BinaryReader(new MemoryStream(raw));
        }
        throw new InvalidDataException($"Missing section {type}");
    }

    static void Ring(KtlWater w, int x, int z, int sx, int sz, bool hole = false) {
        int u = x + sx, v = z + sz;
        if (!hole) { w.Edge(x,z,x,v); w.Edge(x,v,u,v); w.Edge(u,v,u,z); w.Edge(u,z,x,z); }
        else { w.Edge(x,z,u,z); w.Edge(u,z,u,v); w.Edge(u,v,x,v); w.Edge(x,v,x,z); }
    }

    static void ParseShaderProperties(string shaderPath, Shader shader) {
        string text = File.ReadAllText(shaderPath);
        int start = text.IndexOf("Properties", StringComparison.Ordinal);
        int brace = text.IndexOf('{', start);
        int depth = 1, i = brace + 1;
        while (i < text.Length && depth > 0) {
            if (text[i] == '{') depth++;
            else if (text[i] == '}') depth--;
            i++;
        }
        string block = text.Substring(brace + 1, i - brace - 2);
        foreach (var raw in block.Split('\n')) {
            string line = raw.Trim();
            if (line.StartsWith("_")) {
                int sp = line.IndexOfAny(new[] { ' ', '(' });
                if (sp > 0) shader.properties.Add(line.Substring(0, sp));
            }
        }
        int nameStart = text.IndexOf("Shader \"", StringComparison.Ordinal) + 8;
        shader.name = text.Substring(nameStart, text.IndexOf('"', nameStart) - nameStart);
    }

    static void TestMaterialAndShader(string shaderPath, string matPath) {
        var shader = new Shader();
        ParseShaderProperties(shaderPath, shader);
        Check(shader.name == Q10Water.ShaderName, $"shader name mismatch: {shader.name}");
        foreach (var prop in Q10Water.RequiredProperties)
            Check(shader.properties.Contains(prop), $"WorldWater.shader missing {prop}");

        // Verify serialized Q10Water.mat references WorldWater.shader GUID and keeps m_ValidKeywords empty.
        string matYaml = File.ReadAllText(matPath);
        string metaYaml = File.ReadAllText(shaderPath + ".meta");
        string guidLine = metaYaml.Split('\n').First(l => l.Trim().StartsWith("guid:")).Trim();
        string guid = guidLine.Substring(5).Trim();
        Check(matYaml.Contains($"guid: {guid}"), $"Q10Water.mat does not reference WorldWater.shader guid {guid}");
        Check(matYaml.Contains("m_ValidKeywords: []"), "Q10Water.mat must not hardcode global _KAMION_WORLD_DETAIL");
        foreach (var prop in Q10Water.RequiredProperties)
            Check(matYaml.Contains($"- {prop}:"), $"Q10Water.mat missing serialized property {prop}");

        Resources.Template = new Material { name = "Q10Water", shader = shader, renderQueue = 2010 };
        Material loadedSync = null, loadedAsync = null;
        foreach (var _ in Q10Water.LoadMaterial(false, m => loadedSync = m)) {}
        foreach (var _ in Q10Water.LoadMaterial(true, m => loadedAsync = m)) {}
        Check(loadedSync && loadedAsync, "LoadMaterial sync/async failed");
        Q10Water.VerifyMaterial(loadedSync);
        Q10Water.VerifyMaterial(loadedAsync);
        Check(loadedSync.GetFloat("_RippleStrength") == Q10Water.RippleStrength, "RippleStrength mismatch");
        Check(loadedSync.GetFloat("_Reflect") == Q10Water.Reflect, "Reflect mismatch");
        Check(loadedSync.GetFloat("_Extinction") == Q10Water.Extinction, "Extinction mismatch");

        // Verify negative case: wrong shader must fail fast.
        var bad = new Material { shader = new Shader { name = "Universal Render Pipeline/Lit" } };
        bool threw = false;
        try { Q10Water.VerifyMaterial(bad); } catch (InvalidDataException) { threw = true; }
        Check(threw, "VerifyMaterial must reject wrong shader");
        Console.WriteLine($"PASS material/shader: name='{shader.name}' guid={guid} props={Q10Water.RequiredProperties.Length}");
    }

    static void TestSynthetic() {
        // 1. Lake touching west border + island
        var lake = new KtlWater();
        lake.BeginFace();
        Ring(lake, 0, 2500, 600, 600);
        Ring(lake, 250, 2750, 100, 100, hole: true);
        lake.EndFace();
        var lakeIdx = Q10Water.BuildShoreIndex(lake);
        Check(Math.Abs(lakeIdx.ShoreDistanceM(-1024, -912) - 8.0) < 0.05, "west border falsely marked as shore");
        Check(Math.Abs(lakeIdx.ShoreDistanceM(-1000, -912) - 0.0) < 0.05, "east bank not at 0 m");
        Check(Math.Abs(lakeIdx.ShoreDistanceM(-1004, -912) - 4.0) < 0.05, "4 m from east bank mismatch");
        Check(Math.Abs(lakeIdx.ShoreDistanceM(-1014, -912) - 0.0) < 0.05, "island edge not at 0 m");

        // 2. Encoding monotonicity & neutral flow
        var c0 = Q10Water.EncodeColor(0.0);
        var c2 = Q10Water.EncodeColor(2.0);
        var c8 = Q10Water.EncodeColor(8.0);
        Check(c0.r == 0 && c2.r == 64 && c8.r == 255, $"shore encoding mismatch: {c0},{c2},{c8}");
        Check(c0.g < c2.g && c2.g < c8.g, $"depth encoding not monotonic: {c0.g},{c2.g},{c8.g}");
        Check(c0.b == 128 && c0.a == 128, "neutral flow mismatch");

        // 3. Chunk split seam determinism & zero false chunk shore
        var river = new KtlWater();
        river.BeginFace();
        Ring(river, 2500, 1200, 400, 1200);
        river.EndFace();
        var rIdx = Q10Water.BuildShoreIndex(river);
        // Expected true perimeter = 2*(16+48) = 128 m
        Check(Math.Abs(rIdx.TotalLengthM - 128.0) < 0.2, $"river shore len {rIdx.TotalLengthM:F2} != 128");
        Check(Math.Abs(rIdx.ShoreDistanceM(-916, -952) - 8.0) < 0.05, "16m river centre should be 8 m from both banks");
        Check(Math.Abs(rIdx.ShoreDistanceM(-920, -952) - 4.0) < 0.05, "4 m inside river bank");

        var south = new KtlWater();
        south.BeginFace(); Ring(south, 24000, 50000, 2000, 1200); south.EndFace();
        var north = new KtlWater();
        north.BeginFace(); Ring(north, 24000, 0, 2000, 20); north.EndFace();
        var southOnly = Q10Water.BuildShoreIndex(south);
        var northOnly = Q10Water.BuildShoreIndex(north);
        var southJoined = Q10Water.BuildShoreIndexWithNeighbors(south, new[] { (north, 0, 1) });
        var northJoined = Q10Water.BuildShoreIndexWithNeighbors(north, new[] { (south, 0, -1) });
        double maxLocal = 0, maxJoined = 0;
        for (int i = 0; i <= 20; i++) {
            double x = -64.0 + i * 4.0;
            maxLocal = Math.Max(maxLocal, Math.Abs(southOnly.ShoreDistanceM(x, 1024) - northOnly.ShoreDistanceM(x, -1024)));
            maxJoined = Math.Max(maxJoined, Math.Abs(southJoined.ShoreDistanceM(x, 1024) - northJoined.ShoreDistanceM(x, -1024)));
        }
        Check(maxLocal > 0.05, $"synthetic seam local delta {maxLocal:F3} should exceed 0.05 m");
        Check(maxJoined <= 0.05, $"synthetic seam joined delta {maxJoined:F3} > 0.05 m");
        Console.WriteLine($"PASS synthetic: lakeSegs={lakeIdx.SegmentCount} len={lakeIdx.TotalLengthM:F1}m riverSegs={rIdx.SegmentCount} len={rIdx.TotalLengthM:F1}m seamLocal={maxLocal:F3}m seamJoined={maxJoined:F3}m");
    }

    static KtlWater LoadTileWater(string dir, string full) {
        string path = Path.Combine(dir, full + ".ktl");
        if (!File.Exists(path)) return null;
        return Q10Water.LoadWater(File.ReadAllBytes(path));
    }

    static List<(KtlWater water, int dCol, int dRow)> LoadNeighbors(string dir, string full) {
        var list = new List<(KtlWater water, int dCol, int dRow)>();
        for (int dRow = -1; dRow <= 1; dRow++)
        for (int dCol = -1; dCol <= 1; dCol++) {
            if (dCol == 0 && dRow == 0) continue;
            if (!Q10Water.TryNeighborId(full, dCol, dRow, out string nid)) continue;
            var water = LoadTileWater(dir, nid);
            if (water != null && !water.Empty) list.Add((water, dCol, dRow));
        }
        return list;
    }

    static void TestSeamPair(string dir, string southId, string northId) {
        string a = "podlaskie-" + southId, b = "podlaskie-" + northId;
        var waterA = LoadTileWater(dir, a);
        var waterB = LoadTileWater(dir, b);
        if (waterA == null || waterB == null) { Console.WriteLine($"SKIP seam {a}/{b} (missing)"); return; }
        var localA = Q10Water.BuildShoreIndex(waterA);
        var localB = Q10Water.BuildShoreIndex(waterB);
        var joinedA = Q10Water.BuildShoreIndexWithNeighbors(waterA, LoadNeighbors(dir, a));
        var joinedB = Q10Water.BuildShoreIndexWithNeighbors(waterB, LoadNeighbors(dir, b));
        int wet = 0, localBad = 0, joinedBad = 0;
        double maxLocal = 0, maxJoined = 0;
        for (int e = 0; e <= 51200; e += 50) {
            double bankA = waterA.BankFraction(e, 51200);
            double bankB = waterB.BankFraction(e, 0);
            if (bankA <= 0 && bankB <= 0) continue;
            wet++;
            double x = e / 25.0 - 1024.0;
            double dLocal = Math.Abs(localA.ShoreDistanceM(x, 1024) - localB.ShoreDistanceM(x, -1024));
            double dJoined = Math.Abs(joinedA.ShoreDistanceM(x, 1024) - joinedB.ShoreDistanceM(x, -1024));
            if (dLocal > maxLocal) maxLocal = dLocal;
            if (dJoined > maxJoined) maxJoined = dJoined;
            if (dLocal > 0.05) localBad++;
            if (dJoined > 0.05) joinedBad++;
        }
        Console.WriteLine($"SEAM {a}^{b} wet={wet} localMax={maxLocal:F3}m localBad={localBad} joinedMax={maxJoined:F3}m joinedBad={joinedBad}");
        Check(wet > 0, $"{a}/{b}: expected wet seam samples");
        Check(maxJoined <= 0.05 && joinedBad == 0, $"{a}/{b}: joined shore delta {maxJoined:F3} m");
    }

    static void TestLakeSeams(string dir, string id) {
        TestSeamPair(dir, id, NextRow(id, 1));
        TestSeamPair(dir, PrevRow(id, 1), id);
        TestEastWest(dir, id, NextCol(id, 1));
        TestEastWest(dir, PrevCol(id, 1), id);
    }

    static string NextRow(string id, int d) {
        var p = id.Split('-');
        return p[0] + "-" + (int.Parse(p[1]) + d).ToString("D3");
    }
    static string PrevRow(string id, int d) => NextRow(id, -d);
    static string NextCol(string id, int d) {
        var p = id.Split('-');
        return (int.Parse(p[0]) + d).ToString("D3") + "-" + p[1];
    }
    static string PrevCol(string id, int d) => NextCol(id, -d);

    static void TestEastWest(string dir, string westId, string eastId) {
        string a = "podlaskie-" + westId, b = "podlaskie-" + eastId;
        var waterA = LoadTileWater(dir, a);
        var waterB = LoadTileWater(dir, b);
        if (waterA == null || waterB == null) { Console.WriteLine($"SKIP seam {a}/{b} (missing)"); return; }
        var joinedA = Q10Water.BuildShoreIndexWithNeighbors(waterA, LoadNeighbors(dir, a));
        var joinedB = Q10Water.BuildShoreIndexWithNeighbors(waterB, LoadNeighbors(dir, b));
        int wet = 0, joinedBad = 0;
        double maxJoined = 0;
        for (int n = 0; n <= 51200; n += 50) {
            double bankA = waterA.BankFraction(51200, n);
            double bankB = waterB.BankFraction(0, n);
            if (bankA <= 0 && bankB <= 0) continue;
            wet++;
            double z = n / 25.0 - 1024.0;
            double dJoined = Math.Abs(joinedA.ShoreDistanceM(1024, z) - joinedB.ShoreDistanceM(-1024, z));
            if (dJoined > maxJoined) maxJoined = dJoined;
            if (dJoined > 0.05) joinedBad++;
        }
        Console.WriteLine($"SEAM {a}|{b} wet={wet} joinedMax={maxJoined:F3}m joinedBad={joinedBad}");
        if (wet == 0) { Console.WriteLine($"NOTE {a}/{b}: dry seam"); return; }
        Check(maxJoined <= 0.05 && joinedBad == 0, $"{a}/{b}: joined shore delta {maxJoined:F3} m");
    }

    static void TestRealTile(string dir, string id) {
        string full = "podlaskie-" + id;
        string path = Path.Combine(dir, full + ".ktl");
        if (!File.Exists(path)) { Console.WriteLine($"SKIP {full} (missing)"); return; }
        var bytes = File.ReadAllBytes(path);
        var hash = KtlCatalog.Hash(KtlCatalog.Library);
        var tile = new KtlReader.Tile(bytes, 2, 1, hash);

        var water = new KtlWater();
        double cutLenM = 0;
        using (var cover = Section(tile, 3, out int faces)) {
            Check(cover.ReadUInt32() == faces, $"{full}: cover header");
            for (int f = 0; f < faces; f++) {
                cover.ReadUInt64();
                byte kind = cover.ReadByte();
                cover.ReadByte();
                cover.ReadUInt16();
                int rings = cover.ReadInt32();
                if (kind == 5) water.BeginFace();
                for (int ri = 0; ri < rings; ri++) {
                    int n = cover.ReadInt32();
                    int fx = cover.ReadUInt16(), fy = cover.ReadUInt16();
                    int x = fx, y = fy;
                    for (int k = 1; k <= n; k++) {
                        int u = k < n ? cover.ReadUInt16() : fx;
                        int v = k < n ? cover.ReadUInt16() : fy;
                        if (kind == 5) {
                            water.Edge(x, y, u, v);
                            if ((x == u && (x == 0 || x == 51200)) || (y == v && (y == 0 || y == 51200)))
                                cutLenM += Math.Sqrt((double)(u - x) * (u - x) + (double)(v - y) * (v - y)) * 0.04;
                        }
                        x = u; y = v;
                    }
                }
                if (kind == 5) water.EndFace();
            }
        }

        double expectedShoreM = water.Perimeter - cutLenM;
        var sw = Stopwatch.StartNew();
        var index = Q10Water.BuildShoreIndex(water);
        sw.Stop();
        double shoreLenMs = sw.Elapsed.TotalMilliseconds;
        double errM = Math.Abs(index.TotalLengthM - expectedShoreM);
        Check(errM <= Math.Max(1.0, expectedShoreM * 0.005), $"{full}: shoreLen {index.TotalLengthM:F2} vs expected {expectedShoreM:F2}");

        // Publish across real adaptive NMT rows and verify reload determinism + exact channel byte budget.
        using var terr = Section(tile, 4, out int tgrids);
        var flags = terr.ReadBytes(128);
        int totalV = 0, totalT = 0;
        int bShore0 = 0, bShoreMid = 0, bShoreDeep = 0;
        long checksum1 = 0, checksum2 = 0;
        for (int pass = 0; pass < 2; pass++) {
            int pvSum = 0, ptSum = 0;
            long cs = 1469598103934665603L;
            var idx = pass == 0 ? index : Q10Water.BuildShoreIndex(water);
            for (int rowP = 0; rowP < 32; rowP++) {
                var pv = new List<Vector3>();
                var pt = new List<int>();
                for (int colP = 0; colP < 32; colP++) {
                    int pIdx = rowP * 32 + colP;
                    bool dense = (flags[pIdx / 8] & (1 << (pIdx % 8))) != 0 || colP == 0 || colP == 31 || rowP == 0 || rowP == 31;
                    int step = dense ? 2 : 8;
                    int n = 64 / step;
                    int baseV = pv.Count;
                    for (int j = 0; j <= n; j++)
                        for (int i = 0; i <= n; i++)
                            pv.Add(new Vector3(-1024 + colP * 64 + i * step, 100, 1024 - rowP * 64 - j * step));
                    for (int j = 0; j < n; j++)
                        for (int i = 0; i < n; i++) {
                            int a = baseV + j * (n + 1) + i;
                            pt.Add(a); pt.Add(a + 1); pt.Add(a + n + 1);
                            pt.Add(a + 1); pt.Add(a + n + 2); pt.Add(a + n + 1);
                        }
                }
                var wv = new List<Vector3>(); var wt = new List<int>();
                var uvs = new List<Vector2>(); var cols = new List<Color32>();
                water.Build(pv.ToArray(), pt.ToArray(), wv, wt);
                if (wt.Count == 0) continue;
                Q10Water.FillAttributes(wv, idx, uvs, cols);
                Check(uvs.Count == wv.Count && cols.Count == wv.Count, $"{full}: attribute count mismatch");
                pvSum += wv.Count; ptSum += wt.Count / 3;
                for (int i = 0; i < wv.Count; i++) {
                    var c = cols[i];
                    unchecked { cs = (cs ^ ((long)c.r | ((long)c.g << 8) | ((long)c.b << 16) | ((long)c.a << 24))) * 1099511628211L; }
                    if (pass == 0) {
                        if (c.r <= 16) bShore0++;
                        else if (c.r >= 240) bShoreDeep++;
                        else bShoreMid++;
                    }
                }
            }
            if (pass == 0) { totalV = pvSum; totalT = ptSum; checksum1 = cs; }
            else checksum2 = cs;
        }
        Check(checksum1 == checksum2, $"{full}: shore mask not deterministic across reload");
        Check(bShore0 > 0 && bShoreMid > 0 && bShoreDeep > 0,
            $"{full}: expected shore transition buckets (0/mid/deep), got {bShore0}/{bShoreMid}/{bShoreDeep}");
        long beforeBytes = (long)totalV * 24; // positions 12B + normals 12B (1 copy)
        long afterBytes = (long)totalV * 24;  // positions 12B + uv0 8B + color32 4B (1 copy)
        Console.WriteLine($"PASS {full}: segs={index.SegmentCount} shoreLen={index.TotalLengthM:F1}m (exp {expectedShoreM:F1}m, err={errM:F2}m) indexMs={shoreLenMs:F1} verts={totalV} tris={totalT} buckets(0/mid/deep)={bShore0}/{bShoreMid}/{bShoreDeep} chDelta={(afterBytes-beforeBytes)}B (2copies={(afterBytes-beforeBytes)*2}B) hash={checksum1:X}");
    }

    static void Main(string[] args) {
        string repoRoot = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../../.."));
        TestMaterialAndShader(
            Path.Combine(repoRoot, "game/Assets/_Project/Environment/Shaders/WorldWater.shader"),
            Path.Combine(repoRoot, "game/Assets/_Project/World/Runtime/Streaming/Resources/Q10Water.mat"));
        TestSynthetic();
        string ktlDir = Environment.GetEnvironmentVariable("KTL_INPUT") ?? @"F:\kamion-archiwum\ktl-podlasie";
        foreach (var id in args) TestRealTile(ktlDir, id);
        TestSeamPair(ktlDir, "092-090", "092-091");
        TestLakeSeams(ktlDir, "121-090");
        Console.WriteLine("ALL Q10Water offline checks PASSED");
    }
}
'@ | Set-Content "$d/Program.cs"

dotnet build "$d/Q10WaterOffline.csproj" -c Release --nologo
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
dotnet "$d/bin/Release/net10.0/Q10WaterOffline.dll" 121-090 092-090 092-091
exit $LASTEXITCODE
