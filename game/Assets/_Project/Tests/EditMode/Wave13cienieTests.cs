using System.Linq;
using System.Reflection;
using Game.Rendering;
using Game.World;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests.EditMode
{
    [NonParallelizable]
    public class Wave13cienieTests
    {
        const BindingFlags PrivateInstance = BindingFlags.Instance | BindingFlags.NonPublic;

        [TestCase("High", "Low", "Low", "High")]
        [TestCase("Low", "High", "Low", "Low")]
        public void ThinArmAndCabinet_ReturnToFreshTier(string first, string second, string third, string last)
        {
            var current = typeof(QualityProfileApplier).GetProperty(nameof(QualityProfileApplier.Current));
            var hasCurrent = typeof(QualityProfileApplier).GetProperty(nameof(QualityProfileApplier.HasCurrent));
            var saved = QualityProfileApplier.Current;
            bool hadTier = QualityProfileApplier.HasCurrent;
            var stats = WorldInstances.Last;
            const string blend = "_KamionImpostorBlend";
            float previousBlend = Shader.GetGlobalFloat(blend);
            try
            {
                var freshHigh = Run("High");
                var freshLow = Run("Low");
                Assert.That(Run(first, second, third, last), Is.EqualTo(last == "High" ? freshHigh : freshLow));
            }
            finally
            {
                current.SetValue(null, saved);
                hasCurrent.SetValue(null, hadTier);
                Shader.SetGlobalFloat(blend, previousBlend);
                WorldInstances.Last = stats;
            }

            (int arm, int cabinet) Run(params string[] sequence)
            {
                var root = new GameObject(nameof(Wave13cienieTests));
                root.SetActive(false);
                var world = root.AddComponent<WorldInstances>();
                var set = ScriptableObject.CreateInstance<WorldInstanceSet>();
                world.set = set;
                Material material = null;
                try
                {
                    material = new Material(Shader.Find("Universal Render Pipeline/Lit")) { enableInstancing = true };
                    set.materials = new[] { material };
                    // LOD0 dimensions from ThinShadowCasterTests. No region assets or camera callbacks.
                    set.prototypes = new[]
                    {
                        Box("sign_cantilever_L8_86", new Vector3(8.38f, 8.65f, 0.82f)),
                        Box("street_cabinet", new Vector3(0.90f, 1.40f, 0.40f))
                    };
                    (int arm, int cabinet) draws = default;
                    foreach (string name in sequence)
                    {
                        var tier = QualityProfile.Defaults().Single(t => t.name == name);
                        // Supply only the in-memory snapshot consumed by ReadTier. Avoid Apply and its settings writes.
                        current.SetValue(null, tier);
                        hasCurrent.SetValue(null, true);
                        Call("OnTierApplied", tier);
                        Assert.That(Field<bool>("m_TierRead"), Is.False, name);
                        Call("ReadTier");
                        if (Field<Matrix4x4[][]>("m_Batch") == null) Call("Allocate");
                        draws = (Draw(0), Draw(1));
                        Assert.That(draws, Is.EqualTo((name == "Low" ? 0 : 1, 1)), name);
                    }
                    return draws;
                }
                finally
                {
                    Call("ReleaseMaterials");
                    Object.DestroyImmediate(root);
                    Object.DestroyImmediate(material);
                    Object.DestroyImmediate(set);
                }

                WorldInstanceSet.Prototype Box(string name, Vector3 size)
                {
                    var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    box.transform.SetParent(root.transform, false);
                    box.transform.localScale = size;
                    box.name = name;
                    return new WorldInstanceSet.Prototype
                    {
                        name = name, lods = new[] { box.GetComponent<MeshFilter>().sharedMesh },
                        materialStart = new[] { 0 }, shadowLodMask = 1
                    };
                }

                int Draw(int index)
                {
                    // One LOD per prototype, so its batch slot equals its index.
                    var box = root.transform.GetChild(index);
                    Field<Matrix4x4[][]>("m_Batch")[index][0] = box.localToWorldMatrix;
                    Field<Bounds[]>("m_BatchBounds")[index] = new Bounds(box.position, box.localScale);
                    Field<int[]>("m_BatchCount")[index] = 1;
                    WorldInstances.Last = default;
                    Call("Flush", index, 0);
                    Assert.That(WorldInstances.Last.Draws, Is.EqualTo(1), box.name);
                    return WorldInstances.Last.ShadowDraws;
                }

                T Field<T>(string name) => (T)typeof(WorldInstances).GetField(name, PrivateInstance).GetValue(world);
                void Call(string name, params object[] args) =>
                    typeof(WorldInstances).GetMethod(name, PrivateInstance).Invoke(world, args);
            }
        }
    }
}
