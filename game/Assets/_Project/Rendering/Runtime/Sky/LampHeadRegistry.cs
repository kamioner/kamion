using System;
using System.Collections.Generic;
using UnityEngine;

namespace Game.Rendering
{
    /// <summary>Active sets of region-local lamp heads, flattened in world space for lights, pools and glare.</summary>
    internal sealed class LampHeadRegistry
    {
        sealed class Source
        {
            public Transform Root;
            public Vector3[] Heads;
            public Vector4[] Axes;
            public int Count;
            public Vector3 Origin;
        }

        readonly Dictionary<int, Source> m_Sources = new Dictionary<int, Source>();
        bool m_Dirty;
        Vector3[] m_Heads = Array.Empty<Vector3>();
        Vector4[] m_Axes = Array.Empty<Vector4>();

        public Vector3[] Heads => m_Heads;
        public Vector4[] Axes => m_Axes;
        public int Count { get; private set; }

        public void Register(int owner, Transform root, Vector3[] heads, Vector4[] axes, int count)
        {
            if (count == 0) { Remove(owner); return; }
            if (!m_Sources.TryGetValue(owner, out var source))
            {
                source = new Source();
                m_Sources.Add(owner, source);
            }
            source.Root = root;
            source.Heads = heads;
            source.Axes = axes;
            source.Count = count;
            m_Dirty = true;
        }

        public void Remove(int owner)
        {
            m_Dirty |= m_Sources.Remove(owner);
        }

        // All tile roots have moved by the time the lighting refresh reads them.
        // The steady path checks only the roots and reuses the most recent snapshot.
        public bool Sync()
        {
            int count = 0;
            foreach (var source in m_Sources.Values)
            {
                Vector3 origin = source.Root.position;
                m_Dirty |= !origin.Equals(source.Origin);
                source.Origin = origin;
                count += source.Count;
            }
            if (!m_Dirty) return false;

            if (count > m_Heads.Length)
            {
                int capacity = Math.Max(count, m_Heads.Length * 2);
                m_Heads = new Vector3[capacity];
                m_Axes = new Vector4[capacity];
            }
            int start = 0;
            foreach (var source in m_Sources.Values)
            {
                for (int i = 0; i < source.Count; i++)
                    m_Heads[start + i] = source.Heads[i] + source.Origin;
                Array.Copy(source.Axes, 0, m_Axes, start, source.Count);
                start += source.Count;
            }
            Count = count;
            m_Dirty = false;
            return true;
        }

        public void PickNearest(Vector3 position, int count, int[] picks, float[] distances)
        {
            for (int i = 0; i < count; i++)
            {
                picks[i] = -1;
                distances[i] = float.MaxValue;
            }
            // Insertion into a small fixed list, O(heads × count), with caller-owned scratch arrays.
            for (int h = 0; h < Count; h++)
            {
                float d = (m_Heads[h] - position).sqrMagnitude;
                if (d >= distances[count - 1]) continue;
                int j = count - 1;
                while (j > 0 && distances[j - 1] > d)
                {
                    distances[j] = distances[j - 1];
                    picks[j] = picks[j - 1];
                    j--;
                }
                distances[j] = d;
                picks[j] = h;
            }
        }
    }
}
