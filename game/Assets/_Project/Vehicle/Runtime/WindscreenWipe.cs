using System.Collections.Generic;
using UnityEngine;

namespace Game.Vehicle.Runtime
{
    /// <summary>Binds rain coverage to the resting wiper frames of each TRAKT windscreen LOD.</summary>
    public sealed class WindscreenWipe
    {
        public static readonly int TimingId = Shader.PropertyToID("_WetWiperTiming");
        public static readonly int HistoryId = Shader.PropertyToID("_WetWiperHistory");

        static readonly int k_LeftX = Shader.PropertyToID("_WetWiperLeftX"), k_LeftY = Shader.PropertyToID("_WetWiperLeftY");
        static readonly int k_RightX = Shader.PropertyToID("_WetWiperRightX"), k_RightY = Shader.PropertyToID("_WetWiperRightY");
        static readonly int k_LeftBlade = Shader.PropertyToID("_WetWiperLeftBlade"), k_RightBlade = Shader.PropertyToID("_WetWiperRightBlade");
        const float MaxHistorySeconds = 9f; // Covers the slowest refill, 1 / 0.12 s, in TruckGlass.

        // TRAKT authored_overrides: blade endpoints from body.py:wipers() projected into the parked rig frame
        // (-local X, local Z), in metres. The glass and pivots are separate FBX nodes in all LODs.
        static readonly Vector2 k_LeftStart = new Vector2(0.05822f, 0.13212f), k_LeftTip = new Vector2(0.84908f, 0.14737f);
        static readonly Vector2 k_RightStart = new Vector2(0.05996f, 0.13212f), k_RightTip = new Vector2(0.87967f, 0.14737f);

        readonly List<Renderer> m_Panes = new List<Renderer>(3);
        readonly MaterialPropertyBlock m_Block = new MaterialPropertyBlock();
        Vector4 m_LastTiming;
        float m_LastCycle = -1f;

        public WindscreenWipe(TruckVisualRig rig, Transform left, Transform right)
        {
            foreach (var lod in rig.glassLods)
            {
                if (lod?.renderers == null) continue;
                foreach (var pane in lod.renderers)
                {
                    if (pane == null || !pane.name.StartsWith("GLASS_Windscreen_", System.StringComparison.Ordinal)) continue;
                    pane.GetPropertyBlock(m_Block);
                    var objectToWorld = pane.transform.localToWorldMatrix;
                    BindBlade(left.worldToLocalMatrix * objectToWorld, k_LeftStart, k_LeftTip, WiperDrive.LeftSweepDegrees,
                        k_LeftX, k_LeftY, k_LeftBlade);
                    BindBlade(right.worldToLocalMatrix * objectToWorld, k_RightStart, k_RightTip, WiperDrive.RightSweepDegrees,
                        k_RightX, k_RightY, k_RightBlade);
                    pane.SetPropertyBlock(m_Block);
                    m_Panes.Add(pane);
                }
            }
        }

        void BindBlade(Matrix4x4 paneToBlade, Vector2 start, Vector2 tip, float sweepDegrees, int x, int y, int blade)
        {
            var along = (tip - start).normalized;
            var across = new Vector2(-along.y, along.x);
            var lateral = -paneToBlade.GetRow(0);
            var vertical = paneToBlade.GetRow(2);
            m_Block.SetVector(x, along.x * lateral + along.y * vertical);
            m_Block.SetVector(y, across.x * lateral + across.y * vertical);
            m_Block.SetVector(blade, new Vector4(Vector2.Dot(across, start), start.sqrMagnitude, tip.sqrMagnitude, 1f / sweepDegrees));
        }

        public void Apply(WiperDrive drive)
        {
            var timing = new Vector4(drive.Phase, WiperDrive.StrokeFraction(drive.Phase), drive.CycleSeconds,
                Mathf.Min(drive.SecondsSincePark, MaxHistorySeconds));
            float lastCycle = drive.PreviousCycleSeconds;
            if (timing.Equals(m_LastTiming) && lastCycle == m_LastCycle) return;
            m_LastTiming = timing;
            m_LastCycle = lastCycle;

            foreach (var pane in m_Panes)
            {
                if (pane == null) continue;
                pane.GetPropertyBlock(m_Block);
                m_Block.SetVector(TimingId, timing);
                // y marks the front pane. The shared glass shader also serves headlamps and other glass.
                m_Block.SetVector(HistoryId, new Vector4(lastCycle, 1f, 0f, 0f));
                pane.SetPropertyBlock(m_Block);
            }
        }
    }
}

