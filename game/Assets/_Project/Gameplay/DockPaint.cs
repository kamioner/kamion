using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Game.Gameplay
{
    /// <summary>
    /// Everything the docking help draws in the world: the place for the trailer and the starting place painted on the ground
    /// (seen in the mirrors and every camera), and the predicted trailer path (seen only in the reversing camera).
    /// The ground is sampled once per placement. The path is rebuilt in place, no allocation.
    /// </summary>
    public sealed class DockPaint : IDisposable
    {
        // WORKING_VALUE: colours of temporary road paint; green = the unloading gate would accept this pose.
        public static readonly Color Paint = new Color(0.93f, 0.74f, 0.20f, 0.85f), Good = new Color(0.24f, 0.72f, 0.34f, 0.95f);
        // The path is white until it leads into the place, so it never blends with the yellow place.
        static readonly Color Path = new Color(0.92f, 0.92f, 0.88f, 0.9f);
        const float LineM = 0.14f, BackLineM = 0.30f, LiftM = 0.02f, PieceM = 1f;
        const float AheadM = 12f;   // centre dashes in front of the place, to line up before backing in

        static readonly int k_Color = Shader.PropertyToID("_Color"), k_Lit = Shader.PropertyToID("_Lit"), k_ZTest = Shader.PropertyToID("_ZTest");

        sealed class Mark
        {
            public GameObject Go;
            public Mesh Mesh;
            public Material Material;

            public Mark(string name, Material source)
            {
                Mesh = new Mesh { name = name, hideFlags = HideFlags.DontSave };
                Material = new Material(source) { name = name, hideFlags = HideFlags.DontSave };
                Go = new GameObject(name) { hideFlags = HideFlags.DontSave };
                Go.AddComponent<MeshFilter>().sharedMesh = Mesh;
                var r = Go.AddComponent<MeshRenderer>();
                r.sharedMaterial = Material;
                r.shadowCastingMode = ShadowCastingMode.Off;
                r.receiveShadows = false;
                r.lightProbeUsage = LightProbeUsage.Off;
                r.reflectionProbeUsage = ReflectionProbeUsage.Off;
                Go.SetActive(false);
            }

            public void Show(bool on) { if (Go != null && Go.activeSelf != on) Go.SetActive(on); }

            public void Dispose()
            {
                if (Go != null) UnityEngine.Object.Destroy(Go);
                UnityEngine.Object.Destroy(Mesh);
                UnityEngine.Object.Destroy(Material);
            }
        }

        readonly Mark place, start;
        readonly Material pathMaterial;
        readonly Mesh pathMesh;
        readonly Vector3[] pathPoints;
        readonly int steps;
        readonly List<Vector3> points = new List<Vector3>(1024);
        readonly List<Color> colors = new List<Color>(1024);
        readonly List<int> triangles = new List<int>(1536);

        /// <summary>Null when the material is missing from the build.</summary>
        public static DockPaint Create(int pathSteps)
        {
            var source = Resources.Load<Material>("M_DockGuide");
            if (source != null) return new DockPaint(source, pathSteps);
            Debug.LogWarning("[DOCK] M_DockGuide missing, no lines at the dock");
            return null;
        }

        DockPaint(Material source, int pathSteps)
        {
            place = new Mark("Dock place", source);
            start = new Mark("Dock start", source);
            SetColor(false, 0f);
            start.Material.SetColor(k_Color, Paint);
            steps = pathSteps;
            pathMaterial = new Material(source) { name = "Dock path", hideFlags = HideFlags.DontSave };
            pathMaterial.SetFloat(k_Lit, 0f);
            pathMaterial.SetFloat(k_ZTest, (float)CompareFunction.Always);
            pathPoints = new Vector3[steps * 4 + Rungs.Length * 4];
            pathMesh = new Mesh { name = "Dock path", hideFlags = HideFlags.DontSave };
            pathMesh.MarkDynamic();
            BuildPathTopology();
        }

        public void Dispose()
        {
            place.Dispose();
            start.Dispose();
            UnityEngine.Object.Destroy(pathMesh);
            UnityEngine.Object.Destroy(pathMaterial);
        }

        // ------------------------------------------------------------------ paint on the ground

        public void Show(bool showPlace, bool showStart)
        {
            place.Show(showPlace);
            start.Show(showStart);
        }

        /// <param name="flash">0..1, brighter for a moment when the trailer stands in the place.</param>
        public void SetColor(bool good, float flash)
        {
            var c = good ? Good : Paint;
            float k = 1f + 1.5f * Mathf.Clamp01(flash);
            place.Material.SetColor(k_Color, new Color(c.r * k, c.g * k, c.b * k, c.a));
        }

        /// <summary>Place for the trailer. <paramref name="centre"/> in the scene, +Z of <paramref name="yaw"/> points to the yard.</summary>
        public void BuildPlace(Vector3 centre, Quaternion yaw, float width, float length, IList<Transform> ignore)
        {
            Begin();
            float x = width / 2f, z = length / 2f, half = LineM / 2f;
            // Outer edges of the paint = edges the gate checks.
            Line(new Vector2(-x + half, -z), new Vector2(-x + half, z), LineM, 1f);
            Line(new Vector2(x - half, -z), new Vector2(x - half, z), LineM, 1f);
            Line(new Vector2(-x, -z + BackLineM / 2f), new Vector2(x, -z + BackLineM / 2f), BackLineM, 1f);
            // Open towards the yard: two short ticks, not a line the trailer would have to cross.
            Line(new Vector2(-x, z - half), new Vector2(-x + 0.6f, z - half), LineM, 1f);
            Line(new Vector2(x - 0.6f, z - half), new Vector2(x, z - half), LineM, 1f);
            for (float d = 1f; d < AheadM; d += 2f) Line(new Vector2(0f, z + d), new Vector2(0f, z + d + 1f), 0.10f, 0.6f);
            End(place, centre, yaw, ignore);
        }

        /// <summary>Starting place of the tractor, <paramref name="rearAxle"/> = its origin.</summary>
        public void BuildStart(Vector3 rearAxle, Quaternion heading, IList<Transform> ignore)
        {
            Begin();
            const float x = 1.6f, back = -1.2f, front = 5.4f, tick = 1.2f;
            for (int side = -1; side <= 1; side += 2)
            {
                Line(new Vector2(side * x, back), new Vector2(side * x, back + tick), LineM, 1f);
                Line(new Vector2(side * x, front - tick), new Vector2(side * x, front), LineM, 1f);
                Line(new Vector2(side * x, back), new Vector2(side * (x - tick), back), LineM, 1f);
                Line(new Vector2(side * x, front), new Vector2(side * (x - tick), front), LineM, 1f);
                // Arrow: which way the cab faces.
                Line(new Vector2(0f, front + 2.2f), new Vector2(side * 0.9f, front + 1.1f), 0.18f, 1f);
            }
            End(start, rearAxle, heading, ignore);
        }

        void Begin()
        {
            points.Clear();
            colors.Clear();
            triangles.Clear();
        }

        void Line(Vector2 a, Vector2 b, float width, float alpha)
        {
            var along = b - a;
            int pieces = Mathf.Max(1, Mathf.CeilToInt(along.magnitude / PieceM));
            var across = new Vector2(-along.y, along.x).normalized * (width / 2f);
            for (int i = 0; i <= pieces; i++)
            {
                var p = a + along * (i / (float)pieces);
                int n = points.Count;
                points.Add(new Vector3(p.x - across.x, 0f, p.y - across.y));
                points.Add(new Vector3(p.x + across.x, 0f, p.y + across.y));
                colors.Add(new Color(1f, 1f, 1f, alpha));
                colors.Add(new Color(1f, 1f, 1f, alpha));
                if (i == pieces) continue;
                triangles.Add(n); triangles.Add(n + 1); triangles.Add(n + 2);
                triangles.Add(n + 2); triangles.Add(n + 1); triangles.Add(n + 3);
            }
        }

        void End(Mark mark, Vector3 origin, Quaternion yaw, IList<Transform> ignore)
        {
            for (int i = 0; i < points.Count; i++)
            {
                var world = origin + yaw * points[i];
                world.y = Ground(world, ignore) + LiftM;
                points[i] = Quaternion.Inverse(yaw) * (world - origin);
            }
            mark.Mesh.Clear();
            mark.Mesh.SetVertices(points);
            mark.Mesh.SetColors(colors);
            mark.Mesh.SetTriangles(triangles, 0);
            mark.Go.transform.SetPositionAndRotation(origin, yaw);
        }

        static readonly RaycastHit[] s_Hits = new RaycastHit[32];

        /// <summary>
        /// Yard height near <paramref name="p"/>.y: asphalt or paving first, else the highest ground mesh, else p.y.
        /// Reads collider names, so it allocates: only when something is placed, never per frame.
        /// </summary>
        public static float Ground(Vector3 p, IList<Transform> ignore)
        {
            // WORKING_VALUE: below a loading canopy, deep enough for a sloping yard 30 m away.
            const float up = 3f, down = 6f;
            int n = Physics.RaycastNonAlloc(p + Vector3.up * up, Vector3.down, s_Hits, up + down, ~0, QueryTriggerInteraction.Ignore);
            float paved = float.NegativeInfinity, any = float.NegativeInfinity;
            for (int i = 0; i < n; i++)
            {
                var c = s_Hits[i].collider;
                float y = s_Hits[i].point.y;
                s_Hits[i] = default;
                if (!(c is MeshCollider) || IsUnder(c.transform, ignore)) continue;
                any = Mathf.Max(any, y);
                string name = c.name;
                if (name.StartsWith("col_asphalt", StringComparison.Ordinal) || name.StartsWith("col_paving", StringComparison.Ordinal))
                    paved = Mathf.Max(paved, y);
            }
            return !float.IsNegativeInfinity(paved) ? paved : !float.IsNegativeInfinity(any) ? any : p.y;
        }

        static readonly Collider[] s_Overlaps = new Collider[64];

        /// <summary>True when nothing solid but the combination itself stands in the box (ground below 0.5 m does not count,
        /// same rule as <see cref="SpawnSafety"/>).</summary>
        public static bool Free(Vector3 groundCentre, Quaternion rotation, float width, float length, IList<Transform> ignore)
        {
            var half = new Vector3(width / 2f, (SpawnSafety.BoxTopM - SpawnSafety.BoxBottomM) / 2f, length / 2f);
            var centre = groundCentre + rotation * Vector3.up * ((SpawnSafety.BoxTopM + SpawnSafety.BoxBottomM) / 2f);
            int n = Physics.OverlapBoxNonAlloc(centre, half, s_Overlaps, rotation, ~0, QueryTriggerInteraction.Ignore);
            bool free = n < s_Overlaps.Length;   // a full buffer may hide something
            for (int i = 0; i < n; i++)
            {
                if (!IsUnder(s_Overlaps[i].transform, ignore)) free = false;
                s_Overlaps[i] = null;
            }
            return free;
        }

        static bool IsUnder(Transform t, IList<Transform> roots)
        {
            for (int i = 0; i < roots.Count; i++) if (roots[i] != null && t.IsChildOf(roots[i])) return true;
            return false;
        }

        // ------------------------------------------------------------------ predicted path in the reversing camera

        // Cross lines at these distances behind the bumper (metres driven).
        static readonly float[] Rungs = { 2f, 5f, 10f };
        const float RibbonM = 0.09f, RungM = 0.10f;

        void BuildPathTopology()
        {
            Begin();
            for (int i = 0; i < pathPoints.Length; i++)
            {
                points.Add(Vector3.zero);
                float far = i < steps * 4 ? i / 4 / (float)(steps - 1) : 0.4f;
                colors.Add(new Color(1f, 1f, 1f, Mathf.Lerp(0.95f, 0.35f, far)));
            }
            for (int i = 0; i + 1 < steps; i++)
            {
                Quad(i * 4, i * 4 + 1, i * 4 + 4, i * 4 + 5);
                Quad(i * 4 + 2, i * 4 + 3, i * 4 + 6, i * 4 + 7);
            }
            for (int i = 0; i < Rungs.Length; i++)
            {
                int v = steps * 4 + i * 4;
                Quad(v, v + 1, v + 2, v + 3);
            }
            pathMesh.SetVertices(points);
            pathMesh.SetColors(colors);
            pathMesh.SetTriangles(triangles, 0, false);
            pathMesh.bounds = new Bounds(new Vector3(0f, 0f, -12f), new Vector3(60f, 4f, 60f));
        }

        void Quad(int a, int b, int c, int d)
        {
            triangles.Add(a); triangles.Add(b); triangles.Add(c);
            triangles.Add(c); triangles.Add(b); triangles.Add(d);
        }

        /// <summary>Draws the path for this frame, only for <paramref name="camera"/>. <paramref name="rear"/> = trailer rear
        /// ahead of the kingpin (negative). No allocation.</summary>
        public void DrawPath(ReversePath path, in Matrix4x4 trailer, float width, float rear, bool good, Camera camera)
        {
            if (path.Count < 2) return;
            float x = width / 2f;
            for (int i = 0; i < steps; i++)
            {
                var pose = path[Mathf.Min(i, path.Count - 1)];   // a folding rig shortens the line
                pathPoints[i * 4] = At(pose, -x, rear);
                pathPoints[i * 4 + 1] = At(pose, -x + RibbonM, rear);
                pathPoints[i * 4 + 2] = At(pose, x - RibbonM, rear);
                pathPoints[i * 4 + 3] = At(pose, x, rear);
            }
            for (int r = 0; r < Rungs.Length; r++)
            {
                int v = steps * 4 + r * 4, i = Mathf.RoundToInt((float)(Rungs[r] / path.StepM));
                bool on = i < path.Count;
                var pose = path[on ? i : 0];
                pathPoints[v] = At(pose, -x, rear);
                pathPoints[v + 1] = on ? At(pose, -x, rear - RungM) : pathPoints[v];
                pathPoints[v + 2] = on ? At(pose, x, rear) : pathPoints[v];
                pathPoints[v + 3] = on ? At(pose, x, rear - RungM) : pathPoints[v];
            }
            pathMesh.SetVertices(pathPoints, 0, pathPoints.Length,
                MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontValidateIndices | MeshUpdateFlags.DontNotifyMeshUsers);
            pathMaterial.SetColor(k_Color, good ? Good : Path);
            var rp = new RenderParams(pathMaterial)
            {
                camera = camera, shadowCastingMode = ShadowCastingMode.Off, receiveShadows = false,
                lightProbeUsage = LightProbeUsage.Off, reflectionProbeUsage = ReflectionProbeUsage.Off
            };
            Graphics.RenderMesh(rp, pathMesh, 0, trailer);
        }

        static Vector3 At(in ReversePath.Pose pose, float right, float ahead)
        {
            var (x, z) = pose.Point(right, ahead);
            return new Vector3((float)x, LiftM, (float)z);
        }
    }
}
