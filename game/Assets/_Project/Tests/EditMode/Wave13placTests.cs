using System.Reflection;
using Game.Editor.Setup;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace Game.Tests
{
    public class Wave13placTests
    {
        [Test]
        public void LabPrefab_TwoFreshGraphs_PreserveLocalIdsAndMeshTargets()
        {
            // SaveMeshes has a fixed production path. Exercise the builder's path-aware prefab writer.
            var writer = typeof(DrivingLabSceneBuilder).Assembly
                .GetType("Game.Editor.Setup.DrivingLabFileIds", true)
                .GetMethod("SavePrefab", BindingFlags.Static | BindingFlags.NonPublic);
            Assert.That(writer, Is.Not.Null);

            var scene = EditorSceneManager.NewPreviewScene();
            string folder = "Assets/Plac_" + System.Guid.NewGuid().ToString("N");
            try
            {
                Assert.That(AssetDatabase.CreateFolder("Assets", folder.Substring(7)), Is.Not.Empty);
                string path = folder + "/Meshes.asset";
                AssetDatabase.CreateAsset(new Mesh { name = "Meshes" }, path);
                var a = Triangle(1);
                var b = Triangle(2);
                AssetDatabase.AddObjectToAsset(a, path);
                AssetDatabase.AddObjectToAsset(b, path);
                AssetDatabase.SaveAssetIfDirty(AssetDatabase.LoadMainAssetAtPath(path));
                Assert.That(Id(a).local, Is.Not.EqualTo(Id(b).local));

                string prefab = folder + "/Lab.prefab";
                var first = SaveAndRead(writer, scene, prefab, a, b);
                var second = SaveAndRead(writer, scene, prefab, a, b);
                CollectionAssert.AreEqual(first, second);
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(scene);
                if (AssetDatabase.IsValidFolder(folder))
                    Assert.IsTrue(AssetDatabase.DeleteAsset(folder));
            }
        }

        static Mesh Triangle(float width) => new Mesh
        {
            name = "Ramp",
            vertices = new[] { Vector3.zero, Vector3.forward, Vector3.right * width },
            triangles = new[] { 0, 1, 2 }
        };

        static (string guid, long local) Id(Object obj)
        {
            Assert.IsTrue(AssetDatabase.TryGetGUIDAndLocalFileIdentifier(obj, out string guid, out long local));
            Assert.That(local, Is.Not.Zero);
            return (guid, local);
        }

        static (string, long)[] SaveAndRead(MethodInfo writer, Scene scene, string path, Mesh a, Mesh b)
        {
            var root = new GameObject("Lab");
            SceneManager.MoveGameObjectToScene(root, scene);
            for (int i = 0; i < 2; i++)
            {
                var ramp = new GameObject("Ramp");
                ramp.transform.SetParent(root.transform, false);
                ramp.AddComponent<MeshFilter>().sharedMesh = i == 0 ? a : b;
                ramp.AddComponent<MeshCollider>().sharedMesh = i == 0 ? b : a;
            }
            writer.Invoke(null, new object[] { root, path });
            Object.DestroyImmediate(root);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport | ImportAssetOptions.ForceUpdate);
            var saved = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            Assert.AreEqual(2, saved.transform.childCount);
            var ids = new System.Collections.Generic.List<(string, long)> { Id(saved) };
            for (int i = 0; i < 2; i++)
            {
                var ramp = saved.transform.GetChild(i);
                var filter = ramp.GetComponent<MeshFilter>();
                var collider = ramp.GetComponent<MeshCollider>();
                Assert.AreEqual(i == 0 ? a : b, filter.sharedMesh, $"Ramp[{i}] filter");
                Assert.AreEqual(i == 0 ? b : a, collider.sharedMesh, $"Ramp[{i}] collider");
                ids.Add(Id(ramp.gameObject));
                ids.Add(Id(filter));
                ids.Add(Id(filter.sharedMesh));
                ids.Add(Id(collider));
                ids.Add(Id(collider.sharedMesh));
            }
            return ids.ToArray();
        }
    }
}
