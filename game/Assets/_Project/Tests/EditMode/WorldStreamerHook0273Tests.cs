using WorldAtmosphere = Game.Rendering.WorldAtmosphere;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using Game.Core;
using Game.World;
using Game.World.Streaming;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Game.Tests
{
    /// <summary>
    /// ADR 0273 §10 (D30, s23): the single hook of the driving scene (<see cref="WorldStreamer.TryInstallFromLaunch"/>) and
    /// zero GC in the streamer's steady frame loop. A streamer is built by hand on a synthetic 3 x 1 tile grid (no scenes):
    /// Init on a start root, safe-pose pinning, the widened safety-net rectangle, the origin listener and the per-frame
    /// Update + safety queries counted with <see cref="GcAllocCounter"/> (Recorder "GC.Alloc", ADR 0244 / PR #118 pattern).
    /// The async load / activation / rebase path with real tile scenes is WorldStreamingPlayModeTests (dk65-03 → 04).
    /// </summary>
    public class WorldStreamerHook0273Tests
    {
        const double Size = 2048.0;
        readonly List<GameObject> m_Objects = new List<GameObject>();

        [TearDown]
        public void TearDown()
        {
            WorldStreamer.EnabledOverride = null;
            foreach (var go in m_Objects) if (go != null) UnityEngine.Object.DestroyImmediate(go);
            m_Objects.Clear();
        }

        // B-182 / ADR 0332. Same EPSG:2180 anchors and scaled seconds as cloud-tile-runner.
        [TestCase(1f, 959)]
        [TestCase(3f, 958)]
        public void CloudReturn_PreservesVisiblePhaseAndShaderCoverage(float returnAt, int visible)
        {
            var go = new GameObject("Cloud return");
            m_Objects.Add(go);
            go.SetActive(false); // Leave the scene lighting singleton and render callbacks alone.
            var env = go.AddComponent<Game.Rendering.EnvironmentLighting>();
            var preset = ScriptableObject.CreateInstance<Game.Rendering.LightingPreset>();
            env.presets = new[] { preset };
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
            var start = env.GetType().GetField("m_CloudTileChangedAt", flags);
            var read = env.GetType().GetMethod("CloudTilePhase", flags);
            var saved = (WorldAtmosphere.CloudOverride, WorldAtmosphere.ClearCloudCoverOverride,
                WorldAtmosphere.CloudVariantOverride, WorldAtmosphere.CloudMirrorOverride);
            const string cover = "_KamionClearCloudCover", photo = "_KamionClearCloudPhoto", tex = "_KamionClearCloudTex";
            var oldCover = Shader.GetGlobalFloat(cover);
            var oldPhoto = Shader.GetGlobalFloat(photo);
            var oldTex = Shader.GetGlobalTexture(tex);
            var oldRotation = Shader.GetGlobalMatrix("_KamionClearCloudRotation");

            Texture Frame(float elapsed, int phase, float weight)
            {
                // Seek within this leg without sleeping or changing the editor clock.
                if (elapsed > 0f) start.SetValue(env, Time.time - elapsed);
                object[] args = { 0f };
                Assert.AreEqual(phase, read.Invoke(env, args));
                Assert.AreEqual(weight, (float)args[0], 1e-5f);
                WorldAtmosphere.Push(env, Color.black);
                Assert.AreEqual(1f, Shader.GetGlobalFloat(photo));
                Assert.AreEqual(preset.clearCloudCover * weight, Shader.GetGlobalFloat(cover), 1e-5f);
                var texture = Shader.GetGlobalTexture(tex);
                Assert.IsNotNull(texture);
                TestContext.WriteLine($"leg={elapsed} phase={phase} weight={args[0]} cover={Shader.GetGlobalFloat(cover)} tex={texture.name}");
                return texture;
            }

            try
            {
                WorldAtmosphere.CloudOverride = 1;
                WorldAtmosphere.ClearCloudCoverOverride = null;
                WorldAtmosphere.CloudVariantOverride = null;
                WorldAtmosphere.CloudMirrorOverride = null;
                preset.clearCloudCover = 0.8f; // Synthetic non-unit cover checks multiplication.
                env.SetCloudTile(769803, 598271);
                var a = Frame(0, 959, 1);
                env.SetCloudTile(767755, 598271, fade: true);
                Frame(0, 959, 1);
                if (returnAt > 2f) Assert.AreNotSame(a, Frame(2, 958, 0));
                var before = Frame(returnAt, visible, 0.5f);
                if (visible == 959) Assert.AreSame(a, before);
                env.SetCloudTile(769803, 598271, fade: true);
                Assert.AreSame(before, Frame(0, visible, 0.5f));
                Assert.AreSame(before, Frame(1, visible, 0.25f));
                Assert.AreSame(a, Frame(2, 959, 0));
                Assert.AreSame(a, Frame(3, 959, 0.5f));
                Assert.AreSame(a, Frame(4, 959, 1));
                preset.clearCloudCover = 0f;
                WorldAtmosphere.Push(env, Color.black);
                Assert.AreEqual(0f, Shader.GetGlobalFloat(cover));
                Assert.AreEqual(0f, Shader.GetGlobalFloat(photo));
            }
            finally
            {
                (WorldAtmosphere.CloudOverride, WorldAtmosphere.ClearCloudCoverOverride,
                    WorldAtmosphere.CloudVariantOverride, WorldAtmosphere.CloudMirrorOverride) = saved;
                Shader.SetGlobalFloat(cover, oldCover);
                Shader.SetGlobalFloat(photo, oldPhoto);
                Shader.SetGlobalTexture(tex, oldTex);
                Shader.SetGlobalMatrix("_KamionClearCloudRotation", oldRotation);
                UnityEngine.Object.DestroyImmediate(preset);
            }
        }

        /// <summary>Tiles t0, t1, t2 west to east (2048 m), anchors in the tile centres.</summary>
        [Serializable] sealed class Catalog { public Route[] trips = null; }
        [Serializable] sealed class Route { public string id = null; public string[] tiles = null; }

        [TestCase("etap2-powrot", -1)]
        [TestCase("etap2-powrot", 0)]
        [TestCase("etap2-powrot", 1)]
        [TestCase("etap2-tam", -1)]
        [TestCase("etap2-tam", 0)]
        [TestCase("etap2-tam", 1)]
        [TestCase("etap2-powrot", 26.77)] // p40 first tractor sample in dw678-03
        [TestCase("etap2-powrot", 1, true)]
        [TestCase("etap2-tam", 1, true)]
        public void ResumeSeam(string id, double progress, bool slow = false)
        {
            var graph = TileGraph.LoadDefault();
            var job = Array.Find(JsonUtility.FromJson<Catalog>(
                Resources.Load<TextAsset>("Nav/cargo_trips.authored").text).trips, trip => trip.id == id);
            int direction = Array.IndexOf(job.tiles, "dw678-03") - Array.IndexOf(job.tiles, "dw678-04");
            Assert.AreEqual(1, Math.Abs(direction));
            double offset = direction * progress;
            int start = graph.IndexOf(offset < 0 ? "dw678-04" : "dw678-03");
            int other = graph.IndexOf(offset < 0 ? "dw678-03" : "dw678-04");
            var east = graph.Tiles[graph.IndexOf("dw678-03")];
            var origin = new DriveCheckpoint.Origin(east.anchorX, east.anchorY, east.anchorZ);
            // WORKING_VALUE synthetic rig along the crossing. JSON stays in memory.
            var pos = new Vector3((float)(east.xmin - east.anchorX + offset), -2.07f, -315.88f);
            bool p40 = progress == 26.77;
            float yaw = p40 ? 52.25926f : direction * 90f;
            var rotation = Quaternion.Euler(0, yaw, 0);
            var trailer = pos - rotation * Vector3.forward * 8f;
            var save = new DriveCheckpoint {
                version = DriveCheckpoint.CurrentVersion, regionId = graph.Tiles[start].id,
                roadId = "test", tripId = id, tractor = origin.Capture(pos, yaw),
                trailer = origin.Capture(trailer, yaw)
            };
            Assert.IsTrue(DriveCheckpoint.TryFromJson(save.ToJson(), out var point));
            var root = TileRoot(graph.Tiles[start]);
            var edge = Make("WorldEdge");
            edge.transform.SetParent(root.transform, false);
            var barrier = Make("Closure_00_secondary");
            barrier.transform.SetParent(edge.transform, false);
            var collider = barrier.AddComponent<BoxCollider>();
            // p40 first reported contact. Other rows model a barrier under the trailer.
            barrier.transform.localPosition = p40 ? new Vector3(-1000.65f, -2.28f, -318.88f)
                : trailer + new Vector3((float)(east.anchorX - root.anchorX), (float)(east.anchorZ - root.anchorZ), 0);
            // Region roots are placed at -anchorZ. Edge meshes use absolute elevations.
            barrier.transform.localPosition += Vector3.up * (float)root.anchorZ;
            var body = Make("TrailerEnvelope").AddComponent<BoxCollider>();
            body.size = new Vector3(2.5f, 2f, 12f);
            bool TouchesBarrier()
            {
                Physics.SyncTransforms();
                var frame = new DriveCheckpoint.Origin(root.anchorX, root.anchorY, root.anchorZ);
                Assert.IsTrue(point.TryRestore(frame, out _, out var center));
                return barrier.activeInHierarchy && collider.enabled &&
                    Physics.ComputePenetration(body, center, rotation, collider, barrier.transform.position,
                        barrier.transform.rotation, out _, out _);
            }
            root.GetComponent<WorldBoundary>().closures = new[] {
                new WorldBoundary.Closure { exitSide = offset < 0 ? TileSide.E : TileSide.W, widthM = 8f }
            };
            var stream = Make("Streamer").AddComponent<WorldStreamer>();
            stream.vehicle = Make("Vehicle").transform;
            stream.source = new BuildTileSource(_ => true);
            stream.Init(graph, start, root);
            stream.enabled = false;
            Assert.IsTrue(barrier.activeInHierarchy);
            Assert.IsTrue(TouchesBarrier(), $"expected overlap at {barrier.transform.position}, trailer {trailer}");
            if (progress == 1)
            {
                Assert.IsFalse(graph.Contains(start, point.trailer.east, point.trailer.north));
                Assert.IsTrue(graph.Contains(other, point.trailer.east, point.trailer.north));
                stream.Policy.SetUnavailable(other);
                Assert.IsFalse(stream.PrepareResume(point), "Trailer would spawn on missing ground");
                stream.Policy.SetUnavailable(other, false);
            }
            Assert.IsFalse(stream.PrepareResume(point), "SetPose allowed with live closure");
            var commands = new StreamCommand[graph.Count];
            Assert.AreEqual(1, stream.Policy.Decide(root.anchorX, root.anchorY, 0, 0, commands));
            Assert.AreEqual(other, commands[0].tile, "request neighbour even at distant spawn");
            Assert.IsFalse(stream.PrepareResume(point));
            stream.Policy.SetState(other, TileState.Activating);
            Assert.IsFalse(stream.PrepareResume(point));
            var neighbour = TileRoot(graph.Tiles[other]);
            if (slow)
            {
                var chunk = Make("Chunk_0");
                chunk.transform.SetParent(neighbour.transform, false);
                chunk.SetActive(false);
                stream.activationBudgetMs = 0f; // Force the last chunk and Ready into separate updates.
                const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
                var type = typeof(WorldStreamer);
                var tiles = (Array)type.GetField("m_Tiles", flags).GetValue(stream);
                var tile = tiles.GetValue(other);
                type.GetMethod("Register", flags).Invoke(stream, new object[] { tile, neighbour, null });
                type.GetMethod("Place", flags).Invoke(stream, new[] { tile });
                var step = type.GetMethod("ProgressActivation", flags);
                step.Invoke(stream, null);
                Assert.IsTrue(chunk.activeInHierarchy);
                Assert.AreEqual(TileState.Activating, stream.Policy.StateOf(other));
                Assert.IsFalse(stream.PrepareResume(point));
                Assert.IsNull(stream.FrameOf(other));
                Assert.IsTrue(TouchesBarrier());
                step.Invoke(stream, null);
                Assert.AreEqual(TileState.Ready, stream.Policy.StateOf(other));
            }
            else stream.AdoptVisualQaTile(neighbour);
            Assert.IsTrue(stream.PrepareResume(point));
            Assert.IsFalse(barrier.activeInHierarchy);
            Assert.IsTrue(point.TryRestore(origin, out var a, out var b));
            Assert.AreEqual(pos, a);
            Assert.AreEqual(trailer, b);
            Assert.IsFalse(TouchesBarrier());
            // Temporary demand must expire once the rig is restored.
            Assert.AreEqual(1, stream.Policy.Decide(root.anchorX, root.anchorY, 0, 0, commands));
            Assert.AreEqual(StreamOp.Unload, commands[0].op);
            Assert.AreEqual(other, commands[0].tile);
        }

        [Test]
        public void S26RemoteCornerResumeFitsFourSlots()
        {
            var graph = TileGraph.LoadDefault();
            int start = graph.IndexOf("dw678-06");
            var stream = Make("Streamer").AddComponent<WorldStreamer>();
            stream.vehicle = Make("Vehicle").transform;
            stream.settings.memoryBudgetMB = StreamingSettings.BudgetForTier("Low", true);
            stream.source = new BuildTileSource(_ => true);
            stream.Init(graph, start, TileRoot(graph.Tiles[start]));
            stream.enabled = false;
            // w696350310:6539244909-6539244908. Second pose interpolated on the same edge.
            var point = new DriveCheckpoint {
                version = DriveCheckpoint.CurrentVersion, regionId = "dw678-01",
                roadId = "etap2-powrot", tripId = "test",
                tractor = new DriveCheckpoint.Member { east = 774981.98, north = 589012.357 },
                trailer = new DriveCheckpoint.Member { east = 774984.3272, north = 589005.5148 }
            };
            var commands = new StreamCommand[8];
            bool restored = false;
            for (int step = 0; step < 120; step++)
            {
                if (stream.PrepareResume(point)) { restored = true; break; }
                int n = stream.Policy.Decide(769701, 584212, 0, 0, commands);
                for (int k = 0; k < n; k++)
                {
                    Assert.AreEqual(StreamOp.Load, commands[k].op);
                    TestContext.WriteLine($"step {step}: {commands[k].op} {graph.Tiles[commands[k].tile].id}");
                    stream.AdoptVisualQaTile(TileRoot(graph.Tiles[commands[k].tile]));
                }
                Assert.LessOrEqual(stream.Policy.ResidentCount(), stream.settings.maxTiles);
            }
            Assert.IsTrue(restored, $"Resume stalled with {stream.Policy.ResidentCount()} tiles");
            foreach (string id in new[] { "dw678-06", "dw678-01", "dw669-wiadukt", "dw678-02" })
                Assert.IsNotNull(stream.FrameOf(graph.IndexOf(id)), id);
            point.trailer = new DriveCheckpoint.Member { east = 774922, north = 589056 };
            Assert.IsFalse(stream.PrepareResume(point), "never skip ground under a member");
        }

        static TileGraph Row3()
        {
            var tiles = new List<TileData>();
            for (int c = 0; c < 3; c++)
            {
                double x0 = 700000.0 + c * Size, y0 = 600000.0;
                tiles.Add(new TileData
                {
                    id = "t" + c, xmin = x0, ymin = y0, xmax = x0 + Size, ymax = y0 + Size,
                    anchorX = x0 + Size / 2, anchorY = y0 + Size / 2, anchorZ = 120.0, worldMemoryMB = 50f,
                });
            }
            for (int c = 0; c < 3; c++)
            {
                var ns = new List<NeighborData>();
                if (c > 0) ns.Add(new NeighborData { id = "t" + (c - 1), side = "W", seamM = (float)Size });
                if (c < 2) ns.Add(new NeighborData { id = "t" + (c + 1), side = "E", seamM = (float)Size });
                tiles[c].neighbors = ns.ToArray();
            }
            return new TileGraph(new TileGraphData { schema = TileGraph.Schema, tiles = tiles.ToArray() });
        }

        GameObject Make(string name) { var go = new GameObject(name); m_Objects.Add(go); return go; }

        /// <summary>Tile root as imported (W = its anchor) with a drivable rectangle 100 m inside the tile.</summary>
        WorldRegionRoot StartRoot(TileGraph g) => TileRoot(g.Tiles[0]);

        WorldRegionRoot TileRoot(TileData t)
        {
            var root = Make("Region_" + t.id).AddComponent<WorldRegionRoot>();
            root.regionId = t.id; root.anchorX = t.anchorX; root.anchorY = t.anchorY; root.anchorZ = t.anchorZ;
            var b = root.gameObject.AddComponent<WorldBoundary>();
            b.minEN = new Vector2(-924f, -924f); b.maxEN = new Vector2(924f, 924f);
            return root;
        }

        WorldStreamer HandBuilt(TileGraph g, WorldRegionRoot root, Func<string, bool> inBuild, out Transform vehicle)
        {
            vehicle = Make("Vehicle").transform;
            vehicle.position = new Vector3(0f, 0f, 0f);
            var s = Make("Streamer").AddComponent<WorldStreamer>();
            s.vehicle = vehicle;
            s.decideIntervalS = 0f;   // decide on every Update call
            s.source = new BuildTileSource(inBuild);
            s.Init(g, 0, root);
            return s;
        }

        [TestCase(0f, true)]
        [TestCase(float.MaxValue, false)]
        public void SceneActivation_FinalChunkRespectsFrameBudget(float budget, bool deferReady)
        {
            var graph = Row3();
            var root = StartRoot(graph);
            var chunk = Make("Chunk_0");
            chunk.transform.SetParent(root.transform);
            chunk.SetActive(false);
            var s = HandBuilt(graph, root, _ => true, out _);
            s.activationBudgetMs = budget;
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
            var tiles = (Array)typeof(WorldStreamer).GetField("m_Tiles", flags).GetValue(s);
            var tile = tiles.GetValue(0);
            tile.GetType().GetField("nextChunk").SetValue(tile, 0);
            s.Policy.SetState(0, TileState.Activating);
            var step = typeof(WorldStreamer).GetMethod("ProgressActivation", flags);
            step.Invoke(s, null);
            Assert.IsTrue(chunk.activeInHierarchy);
            Assert.AreEqual(deferReady ? TileState.Activating : TileState.Ready, s.Policy.StateOf(0));
            step.Invoke(s, null);
            Assert.AreEqual(TileState.Ready, s.Policy.StateOf(0));
        }

        // ------------------------------------------------------------------ the hook

        sealed class ThrowingTileSource : ITileSceneSource
        {
            public readonly HashSet<string> HeldLeases = new HashSet<string>();
            public readonly List<string> ReleaseAttempts = new List<string>();

            public bool IsAvailable(string region, string tier) => true;
            public bool FromPack(string region, string tier) => true;

            public IEnumerator Acquire(string region, string tier, Action<bool> done)
            {
                done(HeldLeases.Add(region));
                yield break;
            }

            public void Release(string region, string tier)
            {
                ReleaseAttempts.Add(region);
                if (region == "t1") throw new InvalidOperationException("Synthetic t1 release failure");
                HeldLeases.Remove(region);
            }
        }

        [Test]
        public void DestroyStreamer_CleansAllTilesAfterClearAndLeaseReleaseFailure()
        {
            var shader = Shader.Find("Kamion/World Surface");
            Assert.That(shader, Is.Not.Null);
            var original = new Material(shader);
            bool farRingWasEnabled = FarRing.Enabled;
            var clones = new Material[3];
            try
            {
                FarRing.Enabled = true;
                original.EnableKeyword("_FAR_FACADE");
                var graph = Row3();
                var roots = new[] { StartRoot(graph), TileRoot(graph.Tiles[1]), TileRoot(graph.Tiles[2]) };

                MeshRenderer AddFarSector(WorldRegionRoot root)
                {
                    var edge = Make("WorldEdge").transform;
                    edge.SetParent(root.transform, false);
                    var far = Make("WorldFarField").transform;
                    far.SetParent(edge, false);
                    var sector = Make("FarField_far_north").AddComponent<MeshRenderer>();
                    sector.transform.SetParent(far, false);
                    sector.sharedMaterial = original;
                    return sector;
                }

                var sectors = Array.ConvertAll<WorldRegionRoot, MeshRenderer>(roots, AddFarSector);
                var streamer = HandBuilt(graph, roots[0], _ => true, out _);
                streamer.AdoptVisualQaTile(roots[1]);
                streamer.AdoptVisualQaTile(roots[2]);
                for (int i = 0; i < clones.Length; i++) clones[i] = sectors[i].sharedMaterial;

                Assert.That(Array.FindAll(clones, m => m != null && m != original).Length, Is.EqualTo(3));
                CollectionAssert.AllItemsAreUnique(clones);
                foreach (var clone in clones)
                    Assert.That(clone.IsKeywordEnabled(FarRing.ClipKeyword), Is.True);

                // The synthetic scenes were adopted without loading. Set up post-Acquire lease state explicitly.
                var source = new ThrowingTileSource();
                var tiles = (Array)typeof(WorldStreamer).GetField("m_Tiles", BindingFlags.Instance | BindingFlags.NonPublic)
                    .GetValue(streamer);
                var leased = tiles.GetValue(0).GetType().GetField("leased");
                for (int i = 0; i < tiles.Length; i++)
                {
                    bool acquired = false;
                    var acquire = source.Acquire(graph.Tiles[i].id, streamer.contentTier, ok => acquired = ok);
                    Assert.That(acquire.MoveNext(), Is.False);
                    Assert.That(acquired, Is.True);
                    leased.SetValue(tiles.GetValue(i), true);
                }
                streamer.source = source;

                // Reproduce Clear during unload, before the lease is returned by scene unload completion.
                typeof(WorldStreamer).GetMethod("Clear", BindingFlags.Static | BindingFlags.NonPublic)
                    .Invoke(null, new[] { tiles.GetValue(0) });
                Assert.That(clones[0] == null, Is.True);
                Assert.That(Array.FindAll(clones, m => m != null).Length, Is.EqualTo(2));
                Assert.That(source.ReleaseAttempts, Is.Empty);

                // Unity reports the inner exception as the message and the wrapper in the stack trace.
                LogAssert.Expect(LogType.Exception, "InvalidOperationException: Synthetic t1 release failure");
                // The streamer is initialized by hand in EditMode, so invoke its runtime callback explicitly.
                typeof(WorldStreamer).GetMethod("OnDestroy", BindingFlags.Instance | BindingFlags.NonPublic)
                    .Invoke(streamer, null);

                for (int i = 0; i < clones.Length; i++)
                    Assert.That(clones[i] == null, Is.True, $"Far-ring clone for {graph.Tiles[i].id} survived cleanup");
                CollectionAssert.AreEqual(new[] { "t0", "t1", "t2" }, source.ReleaseAttempts);
                CollectionAssert.AreEquivalent(new[] { "t1" }, source.HeldLeases);
                Assert.That(original != null, Is.True);
            }
            finally
            {
                FarRing.Enabled = farRingWasEnabled;
                foreach (var clone in clones)
                    if (clone != null && clone != original) UnityEngine.Object.DestroyImmediate(clone);
                UnityEngine.Object.DestroyImmediate(original);
            }
        }

        [Test]
        public void S26DetachedResumeWaitsForDistantTrailer()
        {
            var graph = TileGraph.LoadDefault();
            int cab = graph.IndexOf("dw669-wiadukt"), parked = graph.IndexOf("dw669-bacieczki");
            var stream = Make("Streamer").AddComponent<WorldStreamer>();
            stream.vehicle = Make("Vehicle").transform;
            stream.settings.memoryBudgetMB = StreamingSettings.BudgetForTier("Low", true);
            stream.source = new BuildTileSource(_ => true);
            stream.Init(graph, cab, TileRoot(graph.Tiles[cab]));
            stream.enabled = false;
            // dw669-palety, destination and pickup from cargo_trips.authored.json.
            var point = new DriveCheckpoint {
                version = DriveCheckpoint.CurrentVersion, regionId = "dw669-wiadukt",
                roadId = "dw669-palety", tripId = "test",
                tractor = new DriveCheckpoint.Member { east = 775545, north = 589636 },
                trailer = new DriveCheckpoint.Member { east = 774415, north = 593804 }
            };
            Assert.IsTrue(point.IsValid);
            stream.Policy.SetUnavailable(graph.IndexOf("bialystok-bema")); // absent from region_catalog
            var commands = new StreamCommand[8];
            bool restored = false;
            for (int step = 0; step < 8; step++)
            {
                if (stream.PrepareResume(point)) { restored = true; break; }
                int n = stream.Policy.Decide(775545, 589636, 0, 0, commands);
                for (int k = 0; k < n; k++)
                {
                    int i = commands[k].tile;
                    TestContext.WriteLine($"step {step}: {commands[k].op} {graph.Tiles[i].id}");
                    Assert.AreEqual(StreamOp.Load, commands[k].op);
                    stream.Policy.SetState(i, TileState.Activating);
                    Assert.IsFalse(stream.PrepareResume(point));
                    stream.AdoptVisualQaTile(TileRoot(graph.Tiles[i]));
                }
            }
            Assert.IsTrue(restored);
            Assert.IsNotNull(stream.FrameOf(parked), "Resume accepted without dw669-bacieczki");
            stream.Policy.SetUnavailable(parked);
            Assert.IsFalse(stream.PrepareResume(point));
        }

        [Test]
        public void StaticQa_RealNeighbourOpensBothClosuresAndRemovesStubAprons()
        {
            var graph = Row3();
            var a = StartRoot(graph);
            GameObject Edge(WorldRegionRoot r, TileSide side)
            {
                var boundary = r.GetComponent<WorldBoundary>();
                boundary.closures = new[] { new WorldBoundary.Closure { exitSide = side, widthM = 8f } };
                var edge = Make("WorldEdge"); edge.transform.SetParent(r.transform, false);
                foreach (string name in new[] { "Closure_00_test", "Apron", "Apron_E", "Apron_W" })
                    Make(name).transform.SetParent(edge.transform, false);
                return edge;
            }
            var ea = Edge(a, TileSide.E);
            var s = HandBuilt(graph, a, _ => false, out _);
            s.enabled = false;
            Assert.IsTrue(ea.transform.Find("Closure_00_test").gameObject.activeSelf);
            var b = Make("Region_t1").AddComponent<WorldRegionRoot>();
            b.regionId = "t1";
            b.anchorX = graph.Tiles[1].anchorX; b.anchorY = graph.Tiles[1].anchorY; b.anchorZ = graph.Tiles[1].anchorZ;
            var bb = b.gameObject.AddComponent<WorldBoundary>();
            bb.minEN = new Vector2(-924f, -924f); bb.maxEN = new Vector2(924f, 924f);
            var eb = Edge(b, TileSide.W);
            s.AdoptVisualQaTile(b);
            Assert.AreEqual(TileState.Ready, s.Policy.StateOf(1));
            Assert.AreEqual(0, s.Policy.Current, "context must not move the start tile");
            Assert.AreEqual((float)Size, b.transform.position.x);
            foreach (var edge in new[] { ea, eb })
            {
                Assert.IsFalse(edge.transform.Find("Closure_00_test").gameObject.activeSelf);
                Assert.IsFalse(edge.transform.Find("Apron").gameObject.activeSelf);
            }
            Assert.IsFalse(ea.transform.Find("Apron_E").gameObject.activeSelf);
            Assert.IsFalse(eb.transform.Find("Apron_W").gameObject.activeSelf);
            Assert.IsTrue(ea.transform.Find("Apron_W").gameObject.activeSelf, "outer edges remain closed");
            Assert.IsTrue(eb.transform.Find("Apron_E").gameObject.activeSelf);
        }

        [Test]
        public void TryInstallFromLaunch_Off_AddsNothing()
        {
            var host = Make("Host");
            var root = StartRoot(Row3());
            var poses = new SafePoseBuffer(8);
            WorldStreamer.EnabledOverride = null;
            Assert.IsFalse(WorldStreamer.IsRequested(null), "no argument = off (opt-in, ADR 0273 §7)");
            Assert.IsFalse(WorldStreamer.IsRequested("0"));
            Assert.IsTrue(WorldStreamer.IsRequested("1"));
            Assert.IsNull(WorldStreamer.TryInstallFromLaunch(host, root, host.transform, null, null, poses, 2.5f, null));
            Assert.IsNull(WorldStreamer.TryInstallFromLaunch(host, root, host.transform, null, "0", poses, 2.5f, null));
            WorldStreamer.EnabledOverride = false;
            Assert.IsNull(WorldStreamer.TryInstallFromLaunch(host, root, host.transform, null, "1", poses, 2.5f, null), "override wins over the argument");
            Assert.IsNull(host.GetComponent<WorldStreamer>(), "off: no component, the scene is exactly as before");
            var b = root.GetComponent<WorldBoundary>();
            Assert.AreEqual(new Vector2(924f, 924f), b.maxEN, "off: the safety-net rectangle is untouched");
        }

        [Test]
        public void TryInstallFromLaunch_RegionNotInTheShippedGraph_StaysOff()
        {
            var host = Make("Host");
            var root = Make("Region_x").AddComponent<WorldRegionRoot>();
            root.regionId = "no-such-region-0273";
            WorldStreamer.EnabledOverride = true;
            Assert.IsNull(WorldStreamer.TryInstallFromLaunch(host, root, host.transform, null, "1", new SafePoseBuffer(8), 2.5f, null));
            Assert.IsNull(host.GetComponent<WorldStreamer>());
        }

        [Test]
        public void S26ParkedTrailerKeepsGroundUntilItMoves()
        {
            var graph = TileGraph.LoadDefault();
            int cab = graph.IndexOf("dw669-wiadukt"), parked = graph.IndexOf("dw669-bacieczki");
            var root = TileRoot(graph.Tiles[parked]);
            var stream = Make("Streamer").AddComponent<WorldStreamer>();
            stream.vehicle = Make("Vehicle").transform;
            stream.settings.memoryBudgetMB = StreamingSettings.BudgetForTier("Low", true);
            stream.source = new BuildTileSource(_ => true);
            stream.Init(graph, parked, root);
            stream.enabled = false;
            stream.AdoptVisualQaTile(TileRoot(graph.Tiles[cab]));
            // dw669-palety. Recovery has followed the tractor to the other end.
            var trailer = Make("Trailer").transform;
            trailer.position = root.ToUnity(774415, 593804, root.anchorZ);
            stream.vehicle.position = root.ToUnity(775545, 589636, root.anchorZ);
            stream.recoveryPoint = (out Vector3 p) => { p = stream.vehicle.position; return true; };
            typeof(WorldStreamer).GetField("trailer")?.SetValue(stream, trailer);
            var update = typeof(WorldStreamer).GetMethod("UpdatePin", BindingFlags.Instance | BindingFlags.NonPublic);
            var commands = new StreamCommand[8];
            update.Invoke(stream, null);
            stream.Policy.Decide(775545, 589636, 0, 0, commands);
            TestContext.WriteLine($"cab={stream.Policy.Pinned}, dw669-bacieczki={stream.Policy.StateOf(parked)}");
            Assert.AreEqual(cab, stream.Policy.Pinned);
            Assert.AreEqual(TileState.Ready, stream.Policy.StateOf(parked), "Unloading under parked trailer");
            trailer.position = stream.vehicle.position;
            update.Invoke(stream, null);
            stream.Policy.Decide(775545, 589636, 0, 0, commands);
            Assert.AreEqual(TileState.Unloading, stream.Policy.StateOf(parked), "Stale pin");
        }

        [Test]
        public void WidenStartBoundary_CoversTheConnectedAvailableTiles_Only()
        {
            var g = Row3();
            var root = StartRoot(g);
            // t1 in the build, t2 not: the union is t0's drivable rectangle + t1 (t2 never loads).
            var s = HandBuilt(g, root, p => p.Contains("/t1/"), out _);
            Assert.IsTrue(s.WidenStartBoundary(root));
            var b = root.GetComponent<WorldBoundary>();
            Assert.AreEqual(-924f, b.minEN.x, 1e-3f, "west: no neighbour, the drivable rectangle stays");
            Assert.AreEqual(-924f, b.minEN.y, 1e-3f);
            Assert.AreEqual(924f, b.maxEN.y, 1e-3f, "N/S: t1's tile rectangle shrunk by the start's 100 m inset = the same drivable edge");
            Assert.AreEqual((float)(2 * Size - Size / 2) - 100f, b.maxEN.x, 1e-3f, "east: to the drivable far edge of t1 (region-local of t0)");
            // The streamer's own tile rectangle was taken before (the widening does not move it). Before the first decision
            // the available t1 counts as Loading, so the t0/t1 seam is not an outer edge (ADR 0273 §10 pkt 5, D36): the
            // nearest outer edge of a point 100 m inside the east side of t0 is north / south (924 m).
            Assert.IsTrue(s.TryInsideDistance(new Vector3(824f, 0f, 0f), out float inside));
            Assert.AreEqual(924f, inside, 1e-3f);
            // t1 not coming (e.g. left behind / unloaded after a decision): the seam is an outer edge again, 100 m away.
            s.Policy.SetState(1, TileState.Unloading);
            Assert.IsTrue(s.TryInsideDistance(new Vector3(824f, 0f, 0f), out inside));
            Assert.AreEqual(100f, inside, 1e-3f);
        }

        [Test]
        public void LocalUnionBounds_FollowsNeighboursThroughIncludedTilesOnly()
        {
            var g = Row3();
            Assert.IsTrue(g.LocalUnionBounds(0, new[] { true, false, true }, out double minE, out double minN, out double maxE, out double maxN));
            Assert.AreEqual(-Size / 2, minE, 1e-9); Assert.AreEqual(Size / 2, maxE, 1e-9, "t2 is not connected without t1");
            Assert.AreEqual(-Size / 2, minN, 1e-9); Assert.AreEqual(Size / 2, maxN, 1e-9);
            Assert.IsTrue(g.LocalUnionBounds(0, new[] { true, true, true }, out minE, out _, out maxE, out _));
            Assert.AreEqual(2.5 * Size, maxE, 1e-9);
            Assert.IsFalse(g.LocalUnionBounds(0, new[] { true, false, false }, out _, out _, out _, out _, withOrigin: false), "nothing but the origin");
        }

        [Test]
        public void SafePoses_PinTheirTile_AndOriginListenerFollowsTheStreamer()
        {
            var g = Row3();
            var root = StartRoot(g);
            var s = HandBuilt(g, root, p => p.Contains("/t1/"), out _);
            var poses = new SafePoseBuffer(8);
            s.UseSafePoses(poses, 2.5f);
            Assert.IsNotNull(s.recoveryPoint);
            Assert.IsFalse(s.recoveryPoint(out _), "no safe pose yet: the start tile stays pinned");
            poses.Record(Time.time - 10f, new Vector3(1500f, 0f, 0f), 90f);   // in t1 (local east 1500 m of t0)
            Assert.IsTrue(s.recoveryPoint(out Vector3 rp));
            Assert.AreEqual(1, g.TileAt(s.AnchorX + rp.x, s.AnchorY + rp.z));

            Vector3 got = Vector3.zero; int calls = 0;
            s.AddOriginListener(o => { got += o; calls++; });
            FloatingOrigin.Notify(new Vector3(-2048f, 0f, 0f));
            Assert.AreEqual(1, calls); Assert.AreEqual(-2048f, got.x);
            s.RemoveOriginListener();
            FloatingOrigin.Notify(new Vector3(2048f, 0f, 0f));   // restore the process total; the listener is gone
            Assert.AreEqual(1, calls, "unsubscribed with the streamer (OnDestroy)");
            poses.Offset(new Vector3(-2048f, 0f, 0f));
            Assert.IsTrue(poses.TryGet(Time.time, 2.5f, out var pose));
            Assert.AreEqual(1500f - 2048f, pose.position.x, 1e-3f, "rebase moves the safety net's buffer with the world");
        }

        // ------------------------------------------------------------------ zero GC (CLAUDE.md, ADR 0244)

        [Test]
        public void SteadyFrameLoop_UpdateAndSafetyQueries_AllocateNothing()
        {
            var g = Row3();
            var root = StartRoot(g);
            // No neighbour scene in the build: every decision runs (decideIntervalS = 0) and finds nothing to load - the
            // steady state of a long drive inside one tile. Tile events (load, activation, rebase) allocate by design.
            var s = HandBuilt(g, root, _ => false, out var vehicle);
            s.routePath = new FakeRoute { pts = new[] { new Vector3(5000f, 0f, 0f), new Vector3(5100f, 0f, 0f) } };   // ends nowhere near a tile route
            var poses = new SafePoseBuffer(32);
            poses.Record(Time.time - 10f, new Vector3(10f, 0f, 0f), 0f);
            s.UseSafePoses(poses, 2.5f);
            var update = (Action)Delegate.CreateDelegate(typeof(Action), s,
                typeof(WorldStreamer).GetMethod("Update", BindingFlags.Instance | BindingFlags.NonPublic));
            float sink = 0f;
            int frame = 0;
            Action frames = () =>
            {
                for (int i = 0; i < 600; i++, frame++)
                {
                    vehicle.position = new Vector3(-300f + (frame % 600), 0f, 50f);
                    update();
                    if (s.TryInsideDistance(vehicle.position, out float d)) sink += d;
                    if (s.recoveryPoint(out Vector3 rp)) sink += rp.x;
                }
            };
            GcAllocCounter.AssertZero(frames, warmup: frames, message: "WorldStreamer.Update + TryInsideDistance + recovery point must not allocate per frame");
            Assert.Greater(sink, 0f);
        }

        // ------------------------------------------------------------------ route continuation across seams (int-stream-s23)

        sealed class FakeRoute : IStreamedRoute
        {
            public Vector3[] pts;
            public int appends;
            public bool TryGetPathEnd(out Vector3 worldEnd)
            {
                if (pts == null || pts.Length < 2) { worldEnd = default; return false; }
                worldEnd = pts[pts.Length - 1];
                return true;
            }
            public void AppendPath(Vector3[] worldPoints, float[] speedLimitsKmh)
            {
                var n = new Vector3[pts.Length + worldPoints.Length];
                pts.CopyTo(n, 0); worldPoints.CopyTo(n, pts.Length);
                pts = n; appends++;
            }
        }

        static void CallUpdate(WorldStreamer s) =>
            typeof(WorldStreamer).GetMethod("Update", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(s, null);

        [Test]
        public void RouteContinuation_AppendsTheReadyTileRouteStartingAtThePathEnd_Once()
        {
            var g = Row3();
            var root = StartRoot(g);
            var wr = Make("Route_t0").AddComponent<WorldRoute>();
            wr.points = new[] { new Vector3(0f, 0f, 0f), new Vector3(100f, 0f, 0f), new Vector3(200f, 0f, 0f) };
            wr.distances = new[] { 0f, 100f, 200f };
            wr.speedLimitsKmh = new[] { 50f, 50f, 50f };
            var s = HandBuilt(g, root, _ => false, out _);
            Vector3 first = wr.transform.TransformPoint(wr.points[0]);   // after Init placed the route (world anchor + height)

            var far = new FakeRoute { pts = new[] { first + new Vector3(-80f, 0f, 0f), first + new Vector3(-10f, 0f, 0f) } };
            s.routePath = far;
            CallUpdate(s);
            Assert.AreEqual(0, far.appends, "10 m gap > routeJoinM: not the same road, never chained");

            var near = new FakeRoute { pts = new[] { first + new Vector3(-80f, 0f, 0f), first + new Vector3(-1f, 3f, 0.5f) } };
            s.routePath = near;
            CallUpdate(s);
            Assert.AreEqual(1, near.appends, "the Ready tile's route begins at the path end (height ignored): appended");
            Assert.AreEqual(5, near.pts.Length);
            Assert.AreEqual(wr.transform.TransformPoint(wr.points[2]), near.pts[4], "world-space points of the tile route");
            CallUpdate(s);
            Assert.AreEqual(1, near.appends, "a tile route is appended once");
        }

        [Test]
        public void PathFollower_PathEnd_OnlyWhileDrivingWithoutAnExplicitEnd()
        {
            var d = new Game.Controls.PathFollowerDriverInput();
            Assert.IsFalse(d.TryGetPathEnd(out _), "no path");
            d.SetPath(new[] { Vector3.zero, new Vector3(0f, 0f, 100f) });
            Assert.IsFalse(d.TryGetPathEnd(out _), "disabled (not the active autopilot)");
            d.Enabled = true;
            Assert.IsTrue(d.TryGetPathEnd(out Vector3 e));
            Assert.AreEqual(100f, e.z, 1e-4f);
            d.AppendPath(new[] { new Vector3(0f, 0f, 100.2f), new Vector3(0f, 0f, 300f) }, null);
            Assert.AreEqual(300f, d.Length, 0.01f, "the repeated seam point is merged");
            Assert.IsTrue(d.TryGetPathEnd(out e)); Assert.AreEqual(300f, e.z, 1e-4f);
            d.EndS = 150f;
            Assert.IsFalse(d.TryGetPathEnd(out _), "route_end: a measured segment stops where asked, never continued");
        }
    }
}
