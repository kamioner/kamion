using System;
using System.Collections.Generic;
using Game.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace Game.World
{
    /// <summary>
    /// ADR 0124 (review 0114 P1-r8-h): the house plots (chunk nodes <c>plots</c> = fences, gates, garden plants and
    /// <c>plot_ground</c> = lawn, driveway) are drawn with the chunk's LOD0 / LOD1, i.e. to ~300 m x LOD bias. An extra
    /// view (vehicle mirror, reversing camera, reflection capture: <see cref="IExtraViewCamera"/>) shows a fence at 100 m
    /// as a few texels, so while such a camera renders, the plot nodes whose bounds lie further than
    /// <see cref="extraViewRangeM"/> from it are switched off (<c>forceRenderingOff</c>, restored when the camera is done).
    /// Granularity is the chunk (256 m): the plots of the chunk the truck drives through stay in the mirrors.
    /// One component on the region root (WorldSceneBuilder); no allocation per frame.
    /// </summary>
    [ExecuteAlways]
    public sealed class PlotViewCull : MonoBehaviour
    {
        [Tooltip("plots / plot_ground renderers of every chunk (filled by the scene builder).")]
        public Renderer[] renderers = new Renderer[0];
        [Tooltip("Range of the house plots in extra views (mirrors, reversing camera), metres to the node bounds. WORKING_VALUE.")]
        public float extraViewRangeM = 70f;

        /// <summary>Editor / profiler switch: false = plots drawn in extra views as in the main view (ADR 0114 behaviour).</summary>
        public static bool Enabled = true;

        static readonly HashSet<PlotViewCull> s_Active = new();
        readonly List<Renderer> m_Off = new();

        void OnEnable()
        {
            s_Active.Add(this);
            RenderPipelineManager.beginCameraRendering += OnBegin;
            RenderPipelineManager.endCameraRendering += OnEnd;
        }

        void OnDisable()
        {
            RenderPipelineManager.beginCameraRendering -= OnBegin;
            RenderPipelineManager.endCameraRendering -= OnEnd;
            Restore();
            s_Active.Remove(this);
        }

        /// <summary>True when any active region culls this plot node for the given camera.</summary>
        public static bool HiddenFor(Camera cam, Renderer r)
        {
            if (r == null || !UsesPlotCull(cam)) return false;
            Vector3 position = cam.transform.position;
            foreach (var root in s_Active)
            {
                float range = root.extraViewRangeM;
                if (Array.IndexOf(root.renderers, r) >= 0 && IsOutOfRange(r, position, range * range))
                    return true;
            }
            return false;
        }

        static bool UsesPlotCull(Camera cam) => Enabled && cam != null && cam.TryGetComponent(out IExtraViewCamera _);

        static bool IsOutOfRange(Renderer r, Vector3 position, float rangeSquared) =>
            r.bounds.SqrDistance(position) > rangeSquared;

        void OnBegin(ScriptableRenderContext ctx, Camera cam)
        {
            Restore();
            if (!UsesPlotCull(cam)) return;
            // The scene builder can assign renderers after OnEnable. Reserve space once for this array size.
            if (m_Off.Capacity < renderers.Length) m_Off.Capacity = renderers.Length;
            Vector3 position = cam.transform.position;
            float rangeSquared = extraViewRangeM * extraViewRangeM;
            foreach (var r in renderers)
            {
                if (r == null || r.forceRenderingOff || !IsOutOfRange(r, position, rangeSquared)) continue;
                m_Off.Add(r);
                r.forceRenderingOff = true;
            }
        }

        void OnEnd(ScriptableRenderContext ctx, Camera cam) => Restore();

        void Restore()
        {
            foreach (var r in m_Off)
                if (r != null) r.forceRenderingOff = false;
            m_Off.Clear();
        }
    }
}
