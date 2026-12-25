using Game.World;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests
{
    /// <summary>Compact instance TRS (ADR 0025): round trip within 1 mm, fallback to full matrices for shear / mirror.</summary>
    public class WorldInstancePackTests
    {
        [Test]
        public void MatrixBatches_UseLocalRunsAndKeepSparseDrawsUntilFinalFlush()
        {
            var go = new GameObject("tile batches");
            go.SetActive(false);
            var set = ScriptableObject.CreateInstance<WorldInstanceSet>();
            try
            {
                var renderer = go.AddComponent<WorldInstances>();
                renderer.set = set;
                // The prototype library can be shared. Only the runs belong to this tile.
                set.prototypes = new[]
                {
                    new WorldInstanceSet.Prototype { name = "plate_A-4", count = 5000,
                        lods = new Mesh[2], lodEndM = new float[2] },
                    new WorldInstanceSet.Prototype { name = "sign_post", count = 1,
                        lods = new Mesh[1], lodEndM = new float[1] }
                };
                set.runs = new[]
                {
                    new WorldInstanceSet.Run { prototype = 0, count = 1 },
                    new WorldInstanceSet.Run { prototype = 1, start = 1, count = 1024 },
                    new WorldInstanceSet.Run { prototype = 0, start = 1025, count = 2 }
                };
                const System.Reflection.BindingFlags flags = System.Reflection.BindingFlags.NonPublic |
                    System.Reflection.BindingFlags.Instance;
                var type = typeof(WorldInstances);
                type.GetMethod("Allocate", flags).Invoke(renderer, null);
                var batches = (Matrix4x4[][])type.GetField("m_Batch", flags).GetValue(renderer);
                Assert.AreEqual(4, batches[0].Length);
                Assert.AreEqual(4, batches[1].Length);
                Assert.AreEqual(1023, batches[2].Length);
                var append = type.GetMethod("Append", flags);
                var matrices = new Matrix4x4[3];
                for (int lod = 0; lod < 2; lod++)
                    append.Invoke(renderer, new object[] { 0, lod, matrices, 0, 3, new Bounds() });
                var pending = (int[])type.GetField("m_BatchCount", flags).GetValue(renderer);
                Assert.AreEqual(3, pending[0]);
                Assert.AreEqual(3, pending[1]);
            }
            finally
            {
                Object.DestroyImmediate(go);
                Object.DestroyImmediate(set);
            }
        }


        [Test]
        public void PrepareMatrices_SlicesAndFinishesBeforeFirstRenderAfterRebase()
        {
            var go = new GameObject("streamed instances");
            go.SetActive(false);
            var set = ScriptableObject.CreateInstance<WorldInstanceSet>();
            try
            {
                var renderer = go.AddComponent<WorldInstances>();
                renderer.set = set;
                Assert.IsTrue(set.Pack(new[] { Matrix4x4.identity, Matrix4x4.Translate(Vector3.right),
                    Matrix4x4.TRS(Vector3.up, Quaternion.Euler(0, 40, 0), Vector3.one) }));
                Assert.IsFalse(renderer.PrepareMatrices(2));
                Assert.IsFalse(renderer.PrepareMatrices(0));
                go.transform.position = new Vector3(100, 0, -50);
                const System.Reflection.BindingFlags flags = System.Reflection.BindingFlags.NonPublic |
                    System.Reflection.BindingFlags.Instance;
                typeof(WorldInstances).GetMethod("SyncOrigin", flags).Invoke(renderer, null);
                Assert.IsTrue(renderer.PrepareMatrices(0));
                var matrices = (Matrix4x4[])typeof(WorldInstances).GetField("m_World", flags).GetValue(renderer);
                for (int i = 0; i < set.Count; i++)
                {
                    var expected = set.LocalMatrix(i);
                    expected.m03 += 100;
                    expected.m23 -= 50;
                    Assert.AreEqual(expected, matrices[i]);
                }
            }
            finally
            {
                Object.DestroyImmediate(go);
                Object.DestroyImmediate(set);
            }
        }
        [TestCase(true)]
        [TestCase(false)]
        public void FullMatricesAndWear_SyncAfterRendererReloadOrWithoutStreaming(bool reload)
        {
            var set = ScriptableObject.CreateInstance<WorldInstanceSet>();
            var go = new GameObject("tile");
            go.SetActive(false);
            try
            {
                var shear = Matrix4x4.Translate(Vector3.up);
                shear.m01 = 0.5f;
                set.matrices = new[] { Matrix4x4.identity, shear };
                set.instanceWear = new[] { new Color32(), new Color32(255, 0, 51, 255) };
                Assert.IsTrue(set.HasWear);
                var renderer = go.AddComponent<WorldInstances>();
                renderer.set = set;
                if (reload)
                {
                    Assert.IsFalse(renderer.PrepareMatrices(1));
                    Object.DestroyImmediate(go);
                    go = new GameObject("reloaded tile");
                    go.SetActive(false);
                    renderer = go.AddComponent<WorldInstances>();
                    renderer.set = set;
                    Assert.IsFalse(renderer.PrepareMatrices(1));
                }
                const System.Reflection.BindingFlags flags = System.Reflection.BindingFlags.NonPublic |
                    System.Reflection.BindingFlags.Instance;
                foreach (var offset in new[] { new Vector3(12, -3, 5), Vector3.left })
                {
                    go.transform.position = offset;
                    typeof(WorldInstances).GetMethod("SyncOrigin", flags).Invoke(renderer, null);
                    var world = (Matrix4x4[])typeof(WorldInstances).GetField("m_World", flags).GetValue(renderer);
                    var wear = (Vector4[])typeof(WorldInstances).GetField("m_WorldWear", flags).GetValue(renderer);
                    Assert.AreEqual(Matrix4x4.Translate(offset), world[0]);
                    Assert.AreEqual(Matrix4x4.Translate(offset) * shear, world[1]);
                    Assert.AreEqual(Vector4.zero, wear[0]);
                    Assert.IsTrue(wear[1] == new Vector4(1, 0, 0.2f, 1));
                }
            }
            finally
            {
                Object.DestroyImmediate(go);
                Object.DestroyImmediate(set);
            }
        }

        [Test]
        public void Pack_RoundTripsYawStretchAndTilt()
        {
            var mats = new[]
            {
                Matrix4x4.TRS(new Vector3(1234.567f, 131.25f, -987.125f), Quaternion.Euler(0f, 37.3f, 0f), new Vector3(1f, 1.37f, 1f)),
                Matrix4x4.TRS(new Vector3(-12.5f, 140f, 2047.75f), Quaternion.Euler(3.1f, 211f, -2.4f), Vector3.one * 14.2f),
                Matrix4x4.identity,
            };
            var set = ScriptableObject.CreateInstance<WorldInstanceSet>();
            Assert.IsTrue(set.Pack(mats));
            Assert.AreEqual(3, set.Count);
            Assert.AreEqual(0, set.matrices.Length);
            for (int i = 0; i < mats.Length; i++)
            {
                var d = set.LocalMatrix(i);
                Assert.AreEqual(mats[i].GetColumn(3), d.GetColumn(3), "translation is stored exactly");
                for (int c = 0; c < 3; c++)
                    Assert.Less(((Vector3)(d.GetColumn(c) - mats[i].GetColumn(c))).magnitude, 1e-3f * Mathf.Max(1f, ((Vector3)mats[i].GetColumn(c)).magnitude));
                Assert.AreEqual(new Vector3(mats[i].m03, mats[i].m13, mats[i].m23), set.LocalPosition(i));
            }
            Object.DestroyImmediate(set);
        }

        [Test]
        public void Pack_KeepsFullMatricesForMirror()
        {
            var mats = new[] { Matrix4x4.TRS(Vector3.one, Quaternion.identity, new Vector3(-1f, 1f, 1f)) };
            var set = ScriptableObject.CreateInstance<WorldInstanceSet>();
            Assert.IsFalse(set.Pack(mats));
            Assert.AreEqual(1, set.Count);
            Assert.AreEqual(mats[0], set.LocalMatrix(0));
            Object.DestroyImmediate(set);
        }
    }
}
