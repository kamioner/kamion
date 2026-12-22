using System;
using System.IO;

static class Q9StreamOffline
{
    static int passed;

    static void Check(bool ok, string message)
    {
        if (!ok) throw new Exception("FAIL: " + message);
    }

    static void Pass(string name)
    {
        passed++;
        Console.WriteLine("PASS: " + name);
    }

    static string Read(string repo, string relative) =>
        File.ReadAllText(Path.Combine(repo, relative.Replace('/', Path.DirectorySeparatorChar)));

    static string Slice(string source, string start, string end)
    {
        int i = source.IndexOf(start, StringComparison.Ordinal);
        int j = source.IndexOf(end, i + start.Length, StringComparison.Ordinal);
        if (i < 0 || j < 0) throw new Exception("missing slice " + start + " .. " + end);
        return source.Substring(i, j - i);
    }

    static int Main(string[] args)
    {
        string repo = args.Length > 0 ? args[0] : Directory.GetCurrentDirectory();
        string stream = Read(repo, "game/Assets/_Project/World/Runtime/Streaming/WorldStreamer.cs");
        string points = Read(repo, "game/Assets/_Project/World/Runtime/Procedural/KtlPoints.cs");
        string root = Read(repo, "game/Assets/_Project/World/Runtime/Procedural/KtlRoot.cs");
        string contact = Read(repo, "game/Assets/_Project/World/Runtime/Procedural/ContactStrip.cs");
        string forest = Read(repo, "game/Assets/_Project/World/Runtime/Procedural/Q10Forest.cs");

        string onReady = Slice(stream, "void OnKtlReady(Tile t, GameObject go)", "void RegisterKtl(Tile t)");
        string register = Slice(stream, "void RegisterKtl(Tile t)", "void OnDestroy()");
        string activation = Slice(stream, "void ProgressActivation()", "void BeginUnload(Tile t)");
        string unload = Slice(stream, "void BeginUnload(Tile t)", "void ProgressUnloads()");
        string clear = Slice(stream, "static void Clear(Tile t)", "static void ReleaseFarClones(Tile t)");
        string refresh = Slice(stream, "void RefreshEdges(int tile, int leaving)", "float DistanceToTileM(int tile)");
        string far = Slice(stream, "void PushFarRects()", "void ApplyFarSectors(int tile)");
        string fail = Slice(stream, "void FailKtl(Tile t, System.Exception error, bool readPhase = false)", "static void ObserveKtlRead");
        string start = Slice(stream, "void StartKtlLoad(Tile t, string region)", "public event System.Action<string,double> KtlReadyTime");
        string finish = Slice(stream, "void FinishTrace(Tile tile, LoadPhaseTrace.Outcome outcome, float? distance = null)", "LapCursor m_Lap;");
        string beginLoad = Slice(stream, "void BeginLoad(Tile t)", "IEnumerator AcquireThenLoad");

        // --- q9 split is present after merge ---
        Check(onReady.Contains("t.root = root;") && onReady.Contains("t.ktlRegister = true;"),
            "OnKtlReady must keep root ownership and defer Register");
        Check(!onReady.Contains("Register(t, root, null);"),
            "OnKtlReady must not Register in the handoff frame");
        Check(register.Contains("Register(t, root, null);") && register.Contains("Place(t);"),
            "RegisterKtl must Register and Place");
        Check(activation.Contains("if (t.ktl && t.ktlRegister)") && activation.Contains("RegisterKtl(t);"),
            "ProgressActivation must RegisterKtl on a later frame");
        Check(points.Contains("void PrototypeGeometry(") && points.Contains("Mesh UploadPrototype("),
            "KtlPoints must keep the q9 geometry/upload split");
        Check(points.Contains("PrototypeGeometry(name,geometry,uv,out lib.materials[offset+i]);")
            && points.Contains("yield return null;")
            && points.Contains("var mesh=UploadPrototype(name,geometry,uv);"),
            "prototype upload must stay on a separate frame");
        Pass("q9-split-present");

        // --- P0: U-turn / neighbour unload before Register ---
        Check(refresh.Contains("if (t.closures == null || t.groups == null) return;"),
            "RefreshEdges must ignore a KTL root that is not registered yet");
        Check(activation.Contains("if (t.chunks == null) return;"),
            "ProgressActivation must not read chunks before Register");
        Pass("uturn-before-register-guards");

        // --- cancel / unload still releases owned meshes ---
        Check(unload.Contains("if (t.root != null) ReleaseKtl(t.root.gameObject);"),
            "BeginUnload must ReleaseKtl while Register is still pending");
        Check(stream.Contains("go.GetComponent<IKtlRelease>()?.ReleaseOwned();"),
            "ReleaseKtl must call IKtlRelease.ReleaseOwned");
        Check(root.Contains("void IKtlRelease.ReleaseOwned() => OnDestroy();"),
            "KtlRoot must release owned meshes on cancel");
        Check(root.Contains("foreach (var item in owned) if (item) Release(item);"),
            "KtlRoot.OnDestroy must destroy owned meshes");
        Check(points.Contains("mat=Surface(name") && root.Contains("var mat = Own(new Material"),
            "prototype materials stay owned across the geometry/upload yield");
        Check(points.Contains("var mesh=Own(new Mesh { name=name });"),
            "uploaded prototype meshes stay owned");
        Check(root.Contains("if (!transferred)") && root.Contains("owner.OnDestroy();"),
            "abandoned PublishTile must ReleaseOwned");
        Pass("mesh-release-on-cancel");

        // --- retry after helium-ktl-start-blad ---
        Check(fail.Contains("readPhase && IsTransientKtlReadError(error) && t.ktlTransientAttempts < KtlTransientMaxAttempts"),
            "transient IOException must stay retryable");
        Check(fail.Contains("MarkMissing(t.index, transient: true, keepAvailable: true);"),
            "retry must keep the seam closed without SetUnavailable");
        Check(start.Contains("previous error ("),
            "retry log must keep the real failure reason");
        Check(start.Contains("t.ktlTransientAttempts > 0 && Time.realtimeSinceStartup < t.ktlRetryAt"),
            "backoff must suppress premature retry");
        Check(unload.Contains("t.ktlTransientAttempts = 0;") && unload.Contains("t.ktlRetryAt = 0f;"),
            "unload must reset retry counters");
        Check(activation.Contains("t.ktlTransientAttempts = 0;"),
            "Ready must reset retry counters");
        Pass("retry-after-transient-error");

        // --- las + woda survived the merge ---
        Check(points.Contains("Q10ForestAttachSteps") && points.Contains("Q10ForestHlodBuildSteps"),
            "forest HLOD attach from helium-las-zasieg must remain");
        Check(forest.Contains("Q10ForestAttachSteps"),
            "forest attach steps must remain");
        Check(stream.Contains("public static bool TryReadKtl(string id, out byte[] bytes)"),
            "water neighbour read from grok-woda-szew must remain");
        Check(contact.Contains("PrepareMeshStages") && contact.Contains("SetVertexBufferData"),
            "ContactStrip chunked upload must remain");
        Pass("las-and-water-merge");

        // --- regions without KTL ---
        Check(beginLoad.Contains("if (KtlTileAvailable(region))"),
            "KTL load stays behind KtlTileAvailable");
        Check(finish.Contains("if (tile.ktl && outcome == LoadPhaseTrace.Outcome.Ready)"),
            "Ready trace deferral applies only to KTL tiles");
        Check(activation.Contains("using var charge = t.ktl ? Publication.Measure() : default;"),
            "non-KTL activation stays outside the KTL publication ledger");
        Check(stream.Contains("#elif !(UNITY_STANDALONE_WIN && KAMION_EXPERIMENTAL_KTL)")
            && stream.Contains("return false;"),
            "player without experimental KTL keeps KtlEnabled false");
        Pass("regions-without-ktl");

        // --- far rect + pending Ready log ---
        Check(far.Contains("if (t.ktl && t.ktlRegister) continue;"),
            "PushFarRects must skip an unplaced KTL root");
        Check(finish.Contains("if (pendingReadyLog != null) FlushReadyLog();"),
            "a second Ready must flush the previous deferred log");
        Check(clear.Contains("t.ktlRegister = false; t.ktlActivateRoot = false;"),
            "Clear must drop deferred KTL activation flags");
        Pass("far-rect-and-ready-log");

        // --- simulator: U-turn between OnKtlReady and RegisterKtl ---
        var tile = new SimTile { ktl = true };
        SimOnKtlReady(tile);
        Check(tile.root && tile.ktlRegister && tile.closuresNull && tile.state == "Activating",
            "handoff leaves an unregistered owned root");
        bool nre = false;
        try { SimRefreshEdgesUnguarded(tile); }
        catch (NullReferenceException) { nre = true; }
        Check(nre, "unguarded RefreshEdges must NRE on null closures (documents the P0)");
        SimRefreshEdges(tile);
        SimPushFarRects(tile);
        Check(tile.farRects == 0, "unplaced KTL root must not publish a far rect");
        SimBeginUnload(tile);
        Check(!tile.root && tile.released && tile.state == "Unloaded" && !tile.ktlRegister,
            "U-turn unload must ReleaseKtl and clear deferred flags");
        SimOnKtlReady(tile);
        SimRegisterKtl(tile);
        Check(!tile.ktlRegister && !tile.closuresNull && tile.placed, "RegisterKtl places and collects edges");
        SimPushFarRects(tile);
        Check(tile.farRects == 1, "placed Activating tile publishes a far rect");
        Pass("simulator-uturn-and-reregister");

        // --- simulator: non-KTL tile never takes the KTL register path ---
        var scene = new SimTile { ktl = false, root = true, closuresNull = false, state = "Activating" };
        Check(!scene.ktlRegister, "scene tile has no deferred KTL register");
        SimPushFarRects(scene);
        Check(scene.farRects == 1, "non-KTL Activating tile still publishes a far rect");
        Pass("simulator-scene-tile");

        Console.WriteLine("Q9StreamOffline: " + passed + "/" + passed + " ALL PASS");
        return 0;
    }

    sealed class SimTile
    {
        public bool ktl, ktlRegister, root, released, placed, closuresNull = true;
        public string state = "Loading";
        public int farRects;
    }

    static void SimOnKtlReady(SimTile t)
    {
        t.root = true;
        t.ktlRegister = true;
        t.closuresNull = true;
        t.placed = false;
        t.state = "Activating";
        t.released = false;
    }

    static void SimRegisterKtl(SimTile t)
    {
        t.ktlRegister = false;
        t.closuresNull = false;
        t.placed = true;
    }

    static void SimRefreshEdgesUnguarded(SimTile t)
    {
        if (!t.root) return;
        if (t.closuresNull) throw new NullReferenceException();
    }

    static void SimRefreshEdges(SimTile t)
    {
        if (!t.root) return;
        if (t.closuresNull) return;
    }

    static void SimPushFarRects(SimTile t)
    {
        t.farRects = 0;
        if (!t.root || (t.state != "Ready" && t.state != "Activating")) return;
        if (t.ktl && t.ktlRegister) return;
        t.farRects = 1;
    }

    static void SimBeginUnload(SimTile t)
    {
        if (t.root) { t.root = false; t.released = true; }
        t.ktl = false;
        t.ktlRegister = false;
        t.closuresNull = false;
        t.state = "Unloaded";
    }
}
