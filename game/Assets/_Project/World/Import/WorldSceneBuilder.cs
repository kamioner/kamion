using System.Collections.Generic;
using System.IO;
using System.Linq;
using Game.Editor.Setup;
using Game.Gameplay;
using Game.Rendering;
using Game.Rendering.Editor;
using Game.Vehicle.Physics;
using Game.Vehicle.Runtime;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using static Game.World.Import.MiniJson;

namespace Game.World.Import
{
    /// <summary>
    /// Builds the drivable scene of an imported region (WorldC for bialystok-industrial-c): region root at
    /// y = −anchor height (Unity origin = region anchor, ADR 0003), chunks with LODGroups (terrain LOD0–3 by the
    /// manifest's switch distances, roads, markings, bridges), MeshColliders from the separate collision meshes tagged
    /// with <see cref="GroundSurface"/>, a terrain fallback collider (LOD1) in the route corridor, environment lighting
    /// (clear / overcast presets), the world volume, the DrivingLab tractor + trailer at the depot gate with the
    /// DrivingLab bootstrap, the start route, and the visual-QA control cameras.
    /// The scene is generated into Assets/_Generated (gitignored) - regenerate with scripts/import-region.ps1.
    /// </summary>
    public static class WorldSceneBuilder
    {
        public static string SceneNameFor(string region, string tier = "Low") => RegionScenes.SceneNameFor(region, tier);   // one rule (ADR 0229)

        /// <summary>Builds the scene of one content tier: "Low" (Low + Medium quality, WorldC) or "High" (WorldC_High).</summary>
        public static void Build(RegionImporter.Result r, string tier)
        {
            string scenePath = r.ScenePath(tier);
            DrivingVehiclePrefabs.EnsureBuilt();   // D84: before the scene exists (the asset builders import and refresh)
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // ---------------- lighting ----------------
            var sunGo = new GameObject("Sun");
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.shadows = LightShadows.Soft;
            sun.shadowBias = 0.05f; sun.shadowNormalBias = 0.4f;
            sunGo.AddComponent<UniversalAdditionalLightData>();
            var envGo = new GameObject("EnvironmentLighting");
            var env = envGo.AddComponent<EnvironmentLighting>();
            env.presets = LookDevAssets.Presets();
            env.sun = sun;
            env.skyMaterial = AssetDatabase.LoadAssetAtPath<Material>(LookDevAssets.SkyMaterial);
            // ADR 0216: per-region lighting data (season, dusk clock hour, LED colour). Regions not listed keep the defaults.
            string profilesPath = System.IO.Path.Combine(Game.Editor.Build.EditorTools.RepoRoot, "Data/Regions/lighting_profiles.json");
            if (System.IO.File.Exists(profilesPath))
            {
                string applied = RegionLightingProfiles.Parse(System.IO.File.ReadAllText(profilesPath)).ApplyTo(env, r.Region);
                Debug.Log($"[IMPORT] lighting profiles for {r.Region}: {(applied.Length > 0 ? applied : "none")}");
            }
            env.Apply();
            var volGo = new GameObject("WorldVolume");
            var vol = volGo.AddComponent<Volume>();
            vol.isGlobal = true;
            vol.sharedProfile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(LookDevAssets.WorldVolumeProfile);

            // ---------------- region ----------------
            var rootGo = new GameObject("Region_" + r.Region);
            var root = rootGo.AddComponent<WorldRegionRoot>();
            root.regionId = r.Region; root.anchorX = r.AnchorX; root.anchorY = r.AnchorY; root.anchorZ = r.AnchorZ;
            root.chunkSizeM = r.ChunkSize;
            rootGo.transform.position = new Vector3(0f, (float)-r.AnchorZ, 0f);
            var infos = new List<WorldRegionRoot.ChunkInfo>();
            int colliders = 0;
            string budget = Game.Editor.Build.EditorTools.Arg("-cityBudget", "B");
            bool denseLod = k_DenseCityTiles.Contains(r.Region) && budget != "A";
            bool tuned = budget == "B";
            bool earlyStreetCull = (tuned || budget == "B3" || budget == "B31") && tier == "High" &&
                (r.Region == "bialystok-bojary" || r.Region == "bialystok-maczka" || r.Region == "bialystok-mickiewicza");
            // WORKING_VALUE: a 10% shorter world LOD range on the three measured High tiles.
            float worldLodScale = tuned && earlyStreetCull ? 0.9f : 1f;
            foreach (var ch in r.Chunks)
            {
                BuildChunk(ch, rootGo.transform, r, tier, denseLod, earlyStreetCull, earlyStreetCull && (tuned || budget == "B31"), worldLodScale, ref colliders);
                infos.Add(new WorldRegionRoot.ChunkInfo { id = ch.Id, minEN = ch.Min, maxEN = ch.Max, corridor = ch.Corridor, sha256 = ch.Sha256 });
            }
            root.chunks = infos.ToArray();
            // ADR 0124 (review 0114 P1-r8-h): the house plots of chunks further than 70 m are not drawn in mirror cameras.
            var plotNodes = new List<Renderer>();
            foreach (Transform chunk in rootGo.transform)
                foreach (Transform node in chunk)
                    if ((node.name == "plots" || node.name == "plot_ground") && node.TryGetComponent(out MeshRenderer pmr)) plotNodes.Add(pmr);
            if (plotNodes.Count > 0) rootGo.AddComponent<PlotViewCull>().renderers = plotNodes.ToArray();
            // GPU-instanced props and trees (ADR 0012) - in region-root space, like the chunks.
            // Reload by path: NewScene(Single) unloads unreferenced assets, which turns the in-memory reference fake-null.
            var instances = AssetDatabase.LoadAssetAtPath<WorldInstanceSet>($"{r.Dir}/Instances.asset");
            if (instances != null)
            {
                var worldInstances = rootGo.AddComponent<WorldInstances>();
                worldInstances.set = instances;
                worldInstances.lodRangeScale = worldLodScale;
            }
            else Debug.LogWarning("[IMPORT] Instances.asset missing - no props or trees in " + scenePath);
            colliders += BuildPropColliders(r, rootGo.transform);
            BuildBarriers(r, rootGo.transform);
            Physics.SyncTransforms();
            // Region edge (ADR 0082): boundary data, apron to the horizon, road closures before the edge.
            WorldEdgeBuilder.Build(r, rootGo.transform, tier);
            Physics.SyncTransforms();

            // ---------------- route (heights from the collision) ----------------
            var routeGo = new GameObject("Route_start");
            var route = routeGo.AddComponent<WorldRoute>();
            var pts = new Vector3[r.RouteEN.Length];
            // ADR 0350: road surface (top ground mesh), never the terrain under the road; points outside the tile (no hit)
            // are unknown and take their neighbours' height instead of y = 0 (which used to seed the lowest layer).
            float prevY = float.NaN;
            for (int i = 0; i < pts.Length; i++)
            {
                pts[i] = new Vector3(r.RouteEN[i].x, RouteHeight(r.RouteEN[i].x, r.RouteEN[i].y, prevY), r.RouteEN[i].y);
                if (!float.IsNaN(pts[i].y)) prevY = pts[i].y;
            }
            int unknown = Game.World.RouteGround.FillMissing(pts);
            if (unknown > 0) Debug.Log($"[IMPORT] route: {unknown} of {pts.Length} points without ground (outside the tile), heights from the neighbours (ADR 0350)");
            route.points = pts;
            route.distances = new float[pts.Length];
            for (int i = 1; i < pts.Length; i++)
            {
                Vector3 d = pts[i] - pts[i - 1]; d.y = 0f;
                route.distances[i] = route.distances[i - 1] + d.magnitude;
            }
            route.speedLimitsKmh = r.RouteLimits.Length == pts.Length ? r.RouteLimits : new float[pts.Length];

            // ---------------- vehicle, camera, bootstrap ----------------
            // D84: one installation path for every driving scene - the art TRAKT tractor and curtainsider (built on demand),
            // the graybox only as an announced emergency fallback (DrivingVehiclePrefabs).
            var prefab = DrivingVehiclePrefabs.Tractor(out _, buildIfMissing: false);
            var trailerPrefab = DrivingVehiclePrefabs.Trailer(out _, buildIfMissing: false);
            // ADR 0262: the start of the region catalog (scripts/export-region-catalog.py: 12 m, or behind the region-edge
            // closure when the route starts ON the tile edge - the closure stands up to 60 m inside, ADR 0169), and in
            // any case behind every closure the route enters the tile through (the closures just built above).
            var startBoundary = rootGo.GetComponent<WorldBoundary>();
            var catalogEntry = RegionCatalog.Load()?.Find(r.Region);
            float wantedS = catalogEntry != null ? RegionStart.ClampStartS(catalogEntry.startS, route.Length) : StartClearance.DefaultStartS;
            // ADR 0277: the same zone rule as the runtime (StartSearch): behind the entry closure, in front of the exit closure.
            if (!StartSearch.BakedSpawnS(route.points, route.distances,
                    startBoundary != null ? startBoundary.closures : System.Array.Empty<WorldBoundary.Closure>(), wantedS, out float spawnS))
            {
                if (catalogEntry != null && catalogEntry.noStart)   // ADR 0231 §5a: corner tile, no start expected; the menu does not offer it
                    Debug.Log($"[IMPORT] {r.Region}: corner tile without a standalone start (catalog noStart); spawn left at route_s {wantedS:F1}");
                else
                    Debug.LogError($"[IMPORT] {r.Region}: the start route has no drivable stretch between the region-edge closures; spawn left at route_s {wantedS:F1} (the game refuses this start, ADR 0277)");
            }
            else if (Mathf.Abs(spawnS - wantedS) > 0.01f)
                Debug.LogWarning($"[IMPORT] spawn moved from route_s {wantedS:F1} to {spawnS:F1} m: the catalog start is not between the region-edge closures (python scripts/export-region-catalog.py, ADR 0262/0277)");
            Vector3 spawnPos = route.points.Length > 1 ? route.PointAt(spawnS) : Vector3.zero;
            Vector3 spawnFwd = route.points.Length > 1 ? route.TangentAt(spawnS) : Vector3.forward;
            var spawn = new GameObject("Spawn_DepotGate").transform;
            spawn.SetPositionAndRotation(spawnPos, Quaternion.LookRotation(spawnFwd, Vector3.up));

            var truck = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            truck.transform.SetPositionAndRotation(spawnPos, spawn.rotation);
            var trailerGo = (GameObject)PrefabUtility.InstantiatePrefab(trailerPrefab);
            {
                var data = truck.GetComponent<VehicleBody>().Data;
                var tractorModel = data.CreateModel();
                var trailerModel = data.CreateTrailer();
                _ = new CombinationModel(tractorModel, trailerModel, true);
                CombinationPlacement.Coupled(tractorModel, spawnPos, spawn.rotation, trailerModel, 0f, out Vector3 tp, out Quaternion tq);
                trailerGo.transform.SetPositionAndRotation(tp, tq);
            }
            var dims = DrivingLabSceneBuilder.ReadAndCheckDims();
            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 55f; cam.nearClipPlane = 0.05f; cam.farClipPlane = 3500f;
            cam.clearFlags = CameraClearFlags.Skybox;
            camGo.AddComponent<UniversalAdditionalCameraData>();
            camGo.AddComponent<AudioListener>();
            camGo.transform.SetPositionAndRotation(spawnPos + spawn.rotation * dims.EyePointVehicle, spawn.rotation);
            var applier = camGo.AddComponent<QualityProfileApplier>();
            applier.targetCamera = cam;
            applier.volume = vol;
            // legacy detail textures + the generated PBR sets (ADR 0022): the tier sets their aniso and mip bias
            applier.worldTextures = WorldTextureGenerator.All.Select(AssetDatabase.LoadAssetAtPath<Texture>).Where(t => t != null)
                .Concat(r.PbrTextures.Count > 0 ? r.PbrTextures.ToArray() : WorldPbrMaterials.LoadAll(r.Dir)).ToArray();

            var boot = new GameObject("DrivingLabBootstrap").AddComponent<DrivingLabBootstrap>();
            boot.vehicle = truck.GetComponent<VehicleBody>();
            boot.trailer = trailerGo.GetComponent<TrailerBody>();
            boot.mainCamera = cam;
            boot.spawnPoint = spawn;
            boot.route = route;

            // ---------------- control cameras ----------------
            var qa = new GameObject("ControlCameras").transform;
            Bounds tractorBounds = VehicleBounds(truck.transform);
            Bounds trailerBounds = VehicleBounds(trailerGo.transform);
            float az = (float)r.AnchorZ;
            foreach (var co in r.ControlCameras)
            {
                var c = Obj(co);
                if (Str(c.Get("type")) != "persp") continue;
                var p = Arr(c.Get("pos")); var l = Arr(c.Get("look_at"));
                var pos = new Vector3((float)Num(p[0]), (float)Num(p[2]) - az, (float)Num(p[1]));
                var look = new Vector3((float)Num(l[0]), (float)Num(l[2]) - az, (float)Num(l[1]));
                string id = Str(c.Get("id")).Replace('_', '-');
                string note = Str(c.Get("note"));
                // The exported tile does not contain the starter combination or the Unity closures.
                if (id.StartsWith("route-s", System.StringComparison.Ordinal) &&
                    note.StartsWith("driver eye", System.StringComparison.Ordinal))
                    pos = ClearRouteCamera(id, pos, look, route, (float)Num(c.Get("route_s_m")), rootGo.transform,
                        truck.transform, tractorBounds, trailerGo.transform, trailerBounds);
                Qa(qa, id, pos, look, (float)Num(c.Get("fov_deg")), note);
            }
            // The tractor at the gate (truck on the imported ground, contact shadows) and the cab view down the access road.
            Vector3 side = Vector3.Cross(Vector3.up, spawnFwd);
            Qa(qa, "truck-at-gate", spawnPos + spawnFwd * 11f + side * 7f + Vector3.up * 2.6f, spawnPos + Vector3.up * 1.6f - spawnFwd * 3f, 50f,
                "Tractor + trailer at the depot gate spawn: wheels on the imported collision, shadows, scale against the road.");
            Vector3 eye = spawnPos + spawn.rotation * dims.EyePointVehicle;
            Qa(qa, "cab-gate", eye, eye + spawnFwd * 30f - Vector3.up * 2.2f, 55f, "Driver eye at the spawn, looking along the depot access road.");
            AddEdgeCameras(qa);

            TruckAssetBuilder.AddControlCameras(truck.transform);
            PlaceChase(route, spawnS, rootGo.transform, truck.transform, tractorBounds, trailerGo.transform, trailerBounds);

            // ADR 0282: mesh-only camera estimates for every imported tile, with the PC tier's lens range and LOD bias.
            var pc = PcTierTable.Get(tier == "High" ? PcTier.High : PcTier.Low);
            var report = new List<string> { $"region={r.Region} tier={tier} aspect=16:9 meshOnly=true" };
            foreach (var control in scene.GetRootGameObjects().SelectMany(go => go.GetComponentsInChildren<ControlCamera>(true)))
            {
                var view = control.GetComponent<Camera>();
                float far = view.farClipPlane;
                view.aspect = 16f / 9f;
                view.farClipPlane = pc.cameraFarClip;
                report.Add(Game.Editor.VisualQA.SceneStats.Estimate(view, pc.shadowDistance, pc.shadowCascades,
                    control.id, lodBias: pc.lodBias));
                view.farClipPlane = far;
                view.ResetAspect();
            }
            string reportDir = Path.Combine(Game.Editor.Build.EditorTools.RepoRoot, "artifacts/world/budgets");
            Directory.CreateDirectory(reportDir);
            File.WriteAllLines(Path.Combine(reportDir, $"{r.Region}-{tier}.txt"), report);

            // Collision is cooked at load (no prebaked PhysX data in the APK): save the world MeshColliders disabled and let
            // WorldCollisionCooker bake them in parallel and enable them (ADR 0012 §6).
            var meshColliders = rootGo.GetComponentsInChildren<MeshCollider>(true);
            foreach (var mc in meshColliders) mc.enabled = false;
            rootGo.AddComponent<WorldCollisionCooker>().colliders = meshColliders;

            Directory.CreateDirectory(Path.Combine(Game.Editor.Build.EditorTools.ProjectRoot, Path.GetDirectoryName(scenePath)));
            EditorSceneManager.SaveScene(scene, scenePath);
            AssetDatabase.SaveAssets();
            Debug.Log($"[IMPORT] scene {scenePath} (tier {tier}): {r.Chunks.Count} chunks, {colliders} colliders, route {route.Length:F0} m, spawn {spawnPos}");
            BuildTileScene(scene, r.Region, tier, rootGo, routeGo);
        }

        /// <summary>
        /// Streamed tile scene (ADR 0235): the scene just saved, reduced to the region root and the start route, saved as
        /// World_&lt;id&gt;[_High]_Tile next to it. Chunks are saved inactive and WorldInstances disabled (the streamer enables
        /// them within a per-frame budget), collision cooking is deferred to worker threads (WorldCollisionCooker.deferCook).
        /// No lights, volume, camera, truck or bootstrap: the running world scene owns those. Leaves the editor in the tile
        /// scene (the full scene file is already written).
        /// </summary>
        static void BuildTileScene(UnityEngine.SceneManagement.Scene scene, string region, string tier, GameObject rootGo, GameObject routeGo)
        {
            foreach (var go in scene.GetRootGameObjects())
                if (go != rootGo && go != routeGo) UnityEngine.Object.DestroyImmediate(go);
            int chunks = 0;
            foreach (Transform c in rootGo.transform)
                if (c.name.StartsWith("Chunk_")) { c.gameObject.SetActive(false); chunks++; }
            if (rootGo.TryGetComponent(out WorldInstances wi)) wi.enabled = false;
            if (rootGo.TryGetComponent(out WorldCollisionCooker cooker)) cooker.deferCook = true;
            string tilePath = RegionScenes.TileScenePathFor(region, tier);
            EditorSceneManager.SaveScene(scene, tilePath);
            AssetDatabase.SaveAssets();
            Debug.Log($"[IMPORT] tile scene {tilePath} (tier {tier}, ADR 0235): region root + route, {chunks} chunks inactive, collision cook deferred");
        }

        /// <summary>Automatic boom barriers of depot gates (MA-003): one kinematic boom with <see cref="DepotBarrier"/> each.</summary>
        static void BuildBarriers(RegionImporter.Result r, Transform parent)
        {
            if (r.PropColliders == null || r.PropColliders.Barriers.Count == 0) return;
            var root = new GameObject("Barriers").transform;
            root.SetParent(parent, false);
            int i = 0;
            foreach (var b in r.PropColliders.Barriers)
            {
                var go = new GameObject($"DepotBarrier_{i++}");
                go.layer = 2;   // Ignore Raycast: wheel rays (UnityGroundQuery) never stand on a boom, bodies still collide
                go.transform.SetParent(root, false);
                go.transform.localPosition = b.M.GetColumn(3);
                go.transform.localRotation = b.M.rotation;
                go.AddComponent<MeshFilter>().sharedMesh = b.Mesh;
                var mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterials = b.Materials;
                var bc = go.AddComponent<BoxCollider>();
                bc.center = new Vector3(b.Length * 0.5f, 0f, 0f);
                bc.size = new Vector3(b.Length, 0.10f, 0.10f);
                var rb = go.AddComponent<Rigidbody>();
                rb.isKinematic = true;
                rb.useGravity = false;
                rb.mass = 14f;
                var bar = go.AddComponent<DepotBarrier>();
                bar.boomLengthM = b.Length;
                bar.openAngleDeg = b.OpenDeg;
                bar.travelSign = b.Travel;
            }
            Debug.Log($"[IMPORT] barriers: {r.PropColliders.Barriers.Count} automatic booms (DepotBarrier)");
        }

        /// <summary>Box colliders of street props (lamps, poles, signal masts, gates...) in the start-route corridor.</summary>
        public static int BuildPropColliders(RegionImporter.Result r, Transform parent)
        {
            if (r.PropColliders == null || r.PropColliders.Count == 0) return 0;
            var root = new GameObject("PropColliders").transform;
            root.SetParent(parent, false);
            Physics.SyncTransforms();
            int onRoad = 0;
            var report = new System.Text.StringBuilder();
            foreach (var (proto, m, local) in r.PropColliders.Items)
            {
                // A prop whose foot stands on a carriageway (col_asphalt from road, not col_yard_asphalt from paved) is
                // a generator placement error (seen: lamp_12m inside Rondo Biezenstwa approach lane, which stopped the
                // route autopilot). It keeps its visual but gets no collider; listed for world-builder.
                Vector3 foot = parent.TransformPoint(m.GetColumn(3));
                if (Physics.Raycast(foot + Vector3.up * 1.0f, Vector3.down, out var hit, 1.6f) &&
                    hit.collider.GetComponent<GroundSurface>() is GroundSurface gs && gs.kind == SurfaceKind.DryAsphalt &&
                    hit.collider.name == "col_asphalt")
                {
                    onRoad++;
                    var lp = m.GetColumn(3);
                    report.AppendLine($"{proto} E {lp.x:F1} N {lp.z:F1}");
                    continue;
                }
                var go = new GameObject(proto);
                go.transform.SetParent(root, false);
                go.transform.localPosition = m.GetColumn(3);
                go.transform.localRotation = m.rotation;
                go.transform.localScale = m.lossyScale;
                var bc = go.AddComponent<BoxCollider>();
                bc.center = local.center;
                bc.size = Vector3.Max(local.size, new Vector3(0.05f, 0.05f, 0.05f));
                go.AddComponent<GroundSurface>().kind = SurfaceKind.Concrete;
                go.isStatic = true;
            }
            if (onRoad > 0)
            {
                Debug.LogWarning($"[IMPORT] {onRoad} props stand on a carriageway (no collider): see artifacts/world/{r.Region}-props-on-road.txt");
                string dir = Path.Combine(Game.Editor.Build.EditorTools.RepoRoot, "artifacts", "world");
                Directory.CreateDirectory(dir);
                File.WriteAllText(Path.Combine(dir, r.Region + "-props-on-road.txt"), report.ToString());
            }
            return r.PropColliders.Count - onRoad;
        }

        static readonly float[] s_RouteHitY = new float[64];

        /// <summary>Road surface height under a route point from the tile's ground meshes (MeshCollider: road surfaces,
        /// kerbs, bridges, terrain; prop boxes and closures are obstacles, not ground). NaN = no ground (outside the tile).
        /// Picking rule: <see cref="Game.World.RouteGround.Pick"/> (ADR 0350).</summary>
        static float RouteHeight(float x, float z, float prevY)
        {
            var hits = Physics.RaycastAll(new Vector3(x, 400f, z), Vector3.down, 800f, ~0, QueryTriggerInteraction.Ignore);
            int n = 0;
            foreach (var h in hits)
                if (h.collider is MeshCollider && n < s_RouteHitY.Length) s_RouteHitY[n++] = h.point.y;
            return Game.World.RouteGround.Pick(s_RouteHitY, n, prevY);
        }

        /// <summary>Ground under a point (QA cameras); under viaducts the hit closest to the previous point's height wins.</summary>
        static Vector3 Ground(Vector3 p, float prevY)
        {
            var hits = Physics.RaycastAll(new Vector3(p.x, 400f, p.z), Vector3.down, 800f);
            if (hits.Length == 0) return new Vector3(p.x, float.IsNaN(prevY) ? 0f : prevY, p.z);
            RaycastHit best = hits[0];
            foreach (var h in hits)
            {
                bool better = float.IsNaN(prevY) ? h.point.y > best.point.y : Mathf.Abs(h.point.y - prevY) < Mathf.Abs(best.point.y - prevY);
                if (better) best = h;
            }
            return best.point;
        }

        // plot_ground (ADR 0114): lawn / driveway of house plots, LOD0 / LOD1 only, no shadows.
        // Layers per LOD (ADR 0012). Distances: manifest switch distances (camera to near chunk edge) + 0.7 chunk.
        // water (ADR 0210): the sheet stays on every LOD (one cheap opaque mesh; a river is visible from far)
        // banks (ADR 0213): reed belt ribbons of the water stage - LOD0 / LOD1 like the plots, no shadows
        // rail_* (ADR 0217): opt-in rail stage - LOD0 full track on High (rail_lod0) / LoD1 on Low, flat ballast strip (rail_lod2)
        // from LOD2 on, crossing panels up to LOD2; no shadows. Regions without the stage have no such nodes (skipped).
        static readonly string[][] k_LowLods =
        {
            new[] { "terrain_band", "road", "bridge", "markings", "paved", "buildings", "furniture", "wires", "plot_ground", "plots", "water", "banks", "rail_lod1", "rail_crossing" },
            new[] { "terrain_lod2", "road", "bridge", "markings", "paved", "buildings_lod1", "furniture", "wires", "plot_ground", "plots", "water", "banks", "rail_lod1", "rail_crossing" },
            new[] { "terrain_lod2", "road", "bridge", "paved", "buildings_lod1", "wires", "water", "rail_lod2", "rail_crossing" },
            new[] { "terrain_lod3", "bridge", "buildings_lod1", "water", "rail_lod2" },
        };
        static readonly string[][] k_HighLods =
        {
            new[] { "terrain_band", "road", "bridge", "markings", "paved", "buildings", "furniture", "wires", "plot_ground", "plots", "water", "banks", "rail_lod0", "rail_crossing" },
            new[] { "terrain_lod1", "road", "bridge", "markings", "paved", "buildings_lod1", "furniture", "wires", "plot_ground", "plots", "water", "banks", "rail_lod1", "rail_crossing" },
            new[] { "terrain_lod2", "road", "bridge", "paved", "buildings_lod1", "wires", "water", "rail_lod2", "rail_crossing" },
            new[] { "terrain_lod3", "bridge", "buildings_lod1", "water", "rail_lod2" },
        };
        static readonly HashSet<string> k_DenseCityTiles = new HashSet<string>
        {
            "bialystok-bojary", "bialystok-wygoda", "bialystok-mickiewicza", "bialystok-maczka",
            "bialystok-kleeberga", "bialystok-krywlany", "bialystok-knyszynska", "bialystok-porosly",
            "bialystok-dojlidy", "bialystok-industrial-c",
            "dw669-starosielce", "dw669-wiadukt"
        };

        static readonly HashSet<string> k_ShadowCasters = new HashSet<string> { "bridge", "buildings", "buildings_lod1", "furniture", "plots" };
        // plots (ADR 0124): kit geometry of the house plots (fences, gates, plants) - LOD0 / LOD1, shadow caster; with
        // plot_ground it is listed in PlotViewCull (shorter range in mirror cameras).

        static void BuildChunk(RegionImporter.Chunk ch, Transform parent, RegionImporter.Result r, string tier, bool denseLod, bool earlyStreetCull, bool earlyFacades, float worldLodScale, ref int colliders)
        {
            var go = new GameObject("Chunk_" + ch.Id);
            go.transform.SetParent(parent, false);
            var byNode = new Dictionary<string, Renderer>();
            foreach (var layer in ch.Layers[tier])
            {
                var child = new GameObject(layer.Node);
                child.transform.SetParent(go.transform, false);
                child.AddComponent<MeshFilter>().sharedMesh = layer.Mesh;
                var mr = child.AddComponent<MeshRenderer>();
                mr.sharedMaterials = layer.Materials;
                mr.shadowCastingMode = k_ShadowCasters.Contains(layer.Node) ? ShadowCastingMode.On : ShadowCastingMode.Off;
                mr.receiveShadows = true;
                mr.lightProbeUsage = LightProbeUsage.Off;
                mr.reflectionProbeUsage = ReflectionProbeUsage.Off;
                byNode[layer.Node] = mr;
            }

            // LODGroup: screen-relative height h = size / (2 d tan(fov/2)) for the switch distance d to the chunk centre.
            var lg = go.AddComponent<LODGroup>();
            float size = r.ChunkSize;
            float H(float d) => Mathf.Clamp(size / (2f * Mathf.Max(d, 1f) * Mathf.Tan(30f * Mathf.Deg2Rad)), 0.0005f, 1f);
            float half = size * 0.70f;
            var table = tier == "High" ? k_HighLods : k_LowLods;
            var lods = new List<LOD>(table.Length + 1);
            for (int i = 0; i < table.Length; i++)
            {
                // Without LOD0 buildings (Low content away from the route) LOD0 shows the LOD1 prisms.
                var names = table[i].Select(n => n == "buildings" && !byNode.ContainsKey("buildings") ? "buildings_lod1" : n);
                if (denseLod && i == 1)
                    names = names.Where(n => n != "plots" && n != "furniture");
                Renderer[] Renderers(IEnumerable<string> layers) => layers.Where(byNode.ContainsKey).Select(n => byNode[n]).ToArray();
                bool switchBuildings = byNode.ContainsKey("buildings") && byNode.ContainsKey("buildings_lod1");
                if (denseLod && i == 0 && (switchBuildings || earlyStreetCull))
                {
                    // B3 shares the existing mid-span switch with street detail (ADR 0282).
                    float streetHeight = H(half + r.LodSwitchM[1] * 0.5f);
                    // The upper storey above the Bojary retaining wall keeps its windows at route_s 612.
                    bool preserveFacade = worldLodScale < 1f && r.Region == "bialystok-bojary";
                    if (preserveFacade) streetHeight *= worldLodScale;
                    float facadeHeight = earlyFacades && switchBuildings && !preserveFacade
                        ? H(half + r.LodSwitchM[1] / 3f) : streetHeight;
                    lods.Add(new LOD(facadeHeight, Renderers(names)));
                    if (switchBuildings)
                        names = names.Select(n => n == "buildings" ? "buildings_lod1" : n);
                    if (facadeHeight > streetHeight)
                        lods.Add(new LOD(streetHeight, Renderers(names)));
                    if (earlyStreetCull)
                        names = names.Where(n => n != "plots" && n != "furniture");
                }
                float h = i + 1 < table.Length ? H(r.LodSwitchM[i + 1] + half) : 0.0005f;
                lods.Add(new LOD(h, Renderers(names)));
            }
            lg.SetLODs(lods.ToArray());
            lg.size = size * worldLodScale;
            lg.localReferencePoint = new Vector3((ch.Min.x + ch.Max.x) * 0.5f, 140f, (ch.Min.y + ch.Max.y) * 0.5f);
            lg.fadeMode = LODFadeMode.None;

            colliders += BuildChunkCollision(ch, go.transform);
        }

        /// <summary>Creates the chunk's <c>Collision</c> child with one <c>MeshCollider</c> + <see cref="GroundSurface"/> per surface.</summary>
        public static int BuildChunkCollision(RegionImporter.Chunk ch, Transform chunkTransform)
        {
            int colliders = 0;
            // Collision (same in every tier): one MeshCollider per surface + terrain fallback.
            var col = new GameObject("Collision");
            col.transform.SetParent(chunkTransform, false);
            foreach (var (mesh, surface) in ch.Collision)
            {
                var c = new GameObject("col_" + surface);
                c.transform.SetParent(col.transform, false);
                // Kerbs: wheel rays only - the graybox body colliders (bumper 0.35 m) touched a 0.14 m roundabout kerb
                // under braking dive (40 t route, |dv| 1.62 m/s at s≈604 m); a real bumper sweeps over kerbs.
                if (surface.Contains("kerb"))
                {
                    int kl = LayerMask.NameToLayer(WorldCollisionCooker.KerbLayerName);
                    if (kl >= 0) c.layer = kl;
                    else Debug.LogWarning("[IMPORT] layer WorldKerb missing - run scripts/setup-project.ps1");
                }
                var mc = c.AddComponent<MeshCollider>();
                mc.sharedMesh = mesh;
                mc.cookingOptions = MeshColliderCookingOptions.CookForFasterSimulation | MeshColliderCookingOptions.EnableMeshCleaning | MeshColliderCookingOptions.WeldColocatedVertices | MeshColliderCookingOptions.UseFastMidphase;
                c.AddComponent<GroundSurface>().kind = RegionImporter.SurfaceKindOf(surface);
                colliders++;
            }
            if (ch.TerrainCollision != null)
            {
                var t = new GameObject("col_terrain");
                t.transform.SetParent(col.transform, false);
                var mc = t.AddComponent<MeshCollider>();
                mc.sharedMesh = ch.TerrainCollision;
                t.AddComponent<GroundSurface>().kind = SurfaceKind.Grass;
                colliders++;
            }
            return colliders;
        }

        static Bounds VehicleBounds(Transform body)
        {
            var result = new Bounds(Vector3.zero, Vector3.zero);
            foreach (var renderer in body.GetComponentsInChildren<MeshRenderer>())
            {
                var bounds = renderer.localBounds;
                var toBody = body.worldToLocalMatrix * renderer.localToWorldMatrix;
                for (int corner = 0; corner < 8; corner++)
                {
                    var sign = new Vector3((corner & 1) == 0 ? -1 : 1, (corner & 2) == 0 ? -1 : 1, (corner & 4) == 0 ? -1 : 1);
                    result.Encapsulate(toBody.MultiplyPoint3x4(bounds.center + Vector3.Scale(bounds.extents, sign)));
                }
            }
            return result;
        }

        static bool HitsVehicle(Vector3 from, Vector3 to, Transform body, Bounds bounds)
        {
            const float lensClearance = 0.35f; // WORKING_VALUE, shared concept with the offline camera check.
            bounds.Expand(2f * lensClearance);
            Vector3 a = body.InverseTransformPoint(from);
            Vector3 d = body.InverseTransformPoint(to) - a;
            return bounds.Contains(a) || bounds.IntersectRay(new Ray(a, d.normalized), out float hit) && hit <= d.magnitude;
        }

        static bool ClearWorldView(Transform world, Vector3 from, Vector3 to)
        {
            const float radius = 0.35f;
            var direction = to - from;
            foreach (var collider in Physics.OverlapSphere(from, radius, ~0, QueryTriggerInteraction.Ignore))
                if (collider.transform.IsChildOf(world)) return false;
            foreach (var hit in Physics.SphereCastAll(from, radius, direction.normalized, direction.magnitude,
                         ~0, QueryTriggerInteraction.Ignore))
                if (hit.collider.transform.IsChildOf(world)) return false;
            return true;
        }

        static Vector3 ClearRouteCamera(string id, Vector3 pos, Vector3 look, WorldRoute route, float station, Transform world,
            Transform truck, Bounds tractor, Transform trailer, Bounds cargo)
        {
            Vector3 direction = look - pos;
            direction.y = 0f;
            direction.Normalize();

            bool Clear(Vector3 eye)
            {
                Vector3 near = Vector3.MoveTowards(eye, look, 16f);
                return !HitsVehicle(eye, near, truck, tractor) && !HitsVehicle(eye, near, trailer, cargo) &&
                    ClearWorldView(world, eye, near);
            }

            if (Clear(pos)) return pos;
            foreach (float lift in new[] { 0f, 1.5f, 3f, 6f, 10f })
                // Near a short route exit the trailer may fill the entire remaining sightline.
                // Try the approach too, keeping the target and the same clearance tests.
                foreach (float advance in new[] { 0f, 4f, 8f, 12f, 16f, 24f, 32f, -8f, -16f, -24f, -32f })
                {
                    if (advance < 0f && (route.points.Length < 2 || station + advance < 0f)) continue;
                    Vector3 candidate = advance < 0f
                        ? route.PointAt(station + advance) + Vector3.up * (2.5f + lift)
                        : pos + direction * advance + Vector3.up * lift;
                    if (Vector3.Dot(look - candidate, direction) < 4f) continue;
                    float ground = RouteHeight(candidate.x, candidate.z, pos.y - 2.5f);
                    if (float.IsNaN(ground)) continue;
                    candidate.y = Mathf.Max(candidate.y, ground + 2.5f);
                    if (Clear(candidate))
                    {
                        Debug.Log($"[IMPORT] VQA {id}: moved {Vector3.Distance(pos, candidate):F2} m for clearance");
                        return candidate;
                    }
                }
            Debug.LogWarning($"[IMPORT] VQA {id}: unresolved clearance around spawn or closures");
            return pos;
        }

        static void PlaceChase(WorldRoute route, float spawnS, Transform world,
            Transform truck, Bounds tractor, Transform trailer, Bounds cargo)
        {
            if (route.points.Length < 2) return;
            // Frame the actual combination. Test the road-height route behind the spawn and the sightlines
            // to both ends of the vehicle. The straight extension of the spawn tangent can be off the carriageway.
            Vector3 rear = trailer.TransformPoint(new Vector3(cargo.center.x, cargo.center.y, cargo.min.z));
            Vector3 rearBottom = trailer.TransformPoint(new Vector3(cargo.center.x, cargo.min.y, cargo.min.z));
            Vector3 cab = truck.TransformPoint(new Vector3(tractor.center.x, tractor.max.y, tractor.max.z));
            foreach (float lift in new[] { 10f, 14f, 20f, 28f }) // WORKING_VALUE for a view over the rear of the trailer.
                foreach (float behind in new[] { 26f, 22f, 18f, 32f })
                {
                    float station = spawnS - behind;
                    Vector3 onRoad = route.PointAt(station);
                    if (station < 0f)
                    {
                        // A control route can start inside a road. Extend it only over a verified paved/gravel surface.
                        onRoad += route.TangentAt(0f) * station;
                        var hits = Physics.RaycastAll(onRoad + Vector3.up * 3f, Vector3.down, 6f, ~0,
                            QueryTriggerInteraction.Ignore);
                        var road = hits.Where(h => h.collider.transform.IsChildOf(world) && h.normal.y > 0.6f &&
                                h.collider.TryGetComponent<GroundSurface>(out var surface) && surface.kind != SurfaceKind.Grass)
                            .OrderBy(h => Mathf.Abs(h.point.y - onRoad.y)).ToArray();
                        if (road.Length == 0) continue;
                        onRoad = road[0].point;
                    }
                    if (Vector3.Dot(rear - onRoad, truck.forward) < 3f) continue;
                    Vector3 pos = onRoad + Vector3.up * lift;
                    if (!ClearWorldView(world, pos, rear) || !ClearWorldView(world, pos, cab)) continue;
                    // Bisect the angular span, so a close, elevated view still includes the bottom of the trailer.
                    var lower = (rearBottom - pos).normalized;
                    var upper = (cab - pos).normalized;
                    if (Vector3.Angle(lower, upper) > 46f) continue; // WORKING_VALUE: leave margin in the 50-degree lens.
                    var rotation = Quaternion.LookRotation(lower + upper, Vector3.up);
                    var group = truck.Find(DrivingLabLayout.VehicleCameraGroup);
                    group.Find("QA_chase").SetPositionAndRotation(pos, rotation);
                    group.Find("QA_chase-hud").SetPositionAndRotation(pos, rotation);
                    Debug.Log($"[IMPORT] VQA chase: route_s {station:F2} m, eye {lift:F1} m above carriageway");
                    return;
                }
            Debug.LogWarning("[IMPORT] VQA chase: no clear view of the combination from the start route");
        }

        static void AddEdgeCameras(Transform qa)
        {
            var defs = new (string id, Vector2 posEN, Vector2 dirEN, string note)[]
            {
                ("edge-north", new Vector2(-837.9f, 936.7f), new Vector2(-0.21f, 0.98f),
                    "Driver eye 2.5 m on al. Tysiaclecia N (~937 m N), looking NNW past the U-20 closure over the northern forest/city edge (ADR 0085)."),
                ("edge-east", new Vector2(934.5f, -931.3f), new Vector2(0.88f, -0.48f),
                    "Driver eye 2.5 m on ul. Gen. W. Andersa E (~935 m E), looking ESE past the U-20 closure over the eastern horizon (ADR 0085)."),
                ("edge-west", new Vector2(-949.8f, 50.8f), new Vector2(-1.00f, -0.09f),
                    "Driver eye 2.5 m on ul. Gen. S. Maczka W (~-950 m E), looking W past the U-20 closure over the western horizon (ADR 0085)."),
                ("edge-south", new Vector2(-267.6f, -965.9f), new Vector2(0.46f, -0.89f),
                    "Driver eye 2.5 m on al. Tysiaclecia S (~-966 m N), looking SSE past the U-20 closure towards Bialostoczek and EC chimneys (ADR 0085)."),
            };
            foreach (var (id, posEN, dirEN, note) in defs)
            {
                if (qa.Find("QA_" + id) != null) continue;
                Vector2 d = dirEN.normalized;
                Vector3 g = Ground(new Vector3(posEN.x, 0f, posEN.y), float.NaN);
                Vector3 pos = g + Vector3.up * 2.5f;
                Vector3 look = new Vector3(posEN.x + d.x * 120f, g.y + 2.0f, posEN.y + d.y * 120f);
                Qa(qa, id, pos, look, 60f, note);
            }
        }

        static void Qa(Transform parent, string id, Vector3 pos, Vector3 lookAt, float fov, string note)
        {
            var go = new GameObject("QA_" + id);
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(lookAt - pos, Vector3.up));
            var cam = go.AddComponent<Camera>();
            cam.fieldOfView = fov; cam.nearClipPlane = 0.1f; cam.farClipPlane = 3500f;
            cam.enabled = false;
            go.AddComponent<UniversalAdditionalCameraData>();
            var qa = go.AddComponent<ControlCamera>();
            qa.id = id; qa.note = note;
        }
    }
}
