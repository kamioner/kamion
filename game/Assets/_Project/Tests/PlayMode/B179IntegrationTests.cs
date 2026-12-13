#if UNITY_EDITOR
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Game.Tests
{
    public class B179IntegrationTests
    {
        // check_export.py ANCHOR_TOLERANCE_M, inclusive on each Unity axis.
        const float LimitMetres = 1e-3f;
        static readonly string[] Anchors = { "CAB_MOUNT_REF", "EYE_POINT", "H_POINT", "WHEEL_CENTRE" };

        static Transform Model(int lod)
        {
            // A clean checkout can stage the three current A6 exports together without rebuilding TRAKT.
            string folder = System.Environment.GetEnvironmentVariable("B179_IMPORT_DIR")
                ?? "Assets/_Generated/Truck/Source/Interior";
            string path = $"{folder}/SM_CabInterior_LOD{lod}.fbx";
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            Assume.That(asset != null, $"Missing raw import {path}");
            return asset.transform;
        }

        static Vector3 Position(Transform root, int lod, string anchor)
        {
            string name = lod == 0 ? anchor : $"{anchor}_LOD{lod}";
            var matches = root.GetComponentsInChildren<Transform>(true).Where(t => t.name == name).ToArray();
            Assert.That(matches.Length, Is.EqualTo(1), $"LOD{lod} {anchor}");
            // InstantiateModel resets the imported root to identity under Interior.
            // Retain every intermediate FBX transform, including unit conversion.
            return root.InverseTransformPoint(matches[0].position);
        }

        [TestCase(1)]
        [TestCase(2)]
        public void ImportedAnchorsMatchCabFrame(int lod)
        {
            var reference = Model(0);
            var candidate = Model(lod);
            var failures = new System.Collections.Generic.List<string>();
            foreach (string anchor in Anchors)
            {
                Vector3 delta = Position(candidate, lod, anchor) - Position(reference, 0, anchor);
                Vector3 mm = delta * 1000f;
                string row = System.FormattableString.Invariant($"LOD{lod} {anchor} {mm.x:F6} {mm.y:F6} {mm.z:F6} mm");
                Debug.Log(row);
                if (!(Mathf.Abs(delta.x) <= LimitMetres && Mathf.Abs(delta.y) <= LimitMetres &&
                      Mathf.Abs(delta.z) <= LimitMetres))
                    failures.Add(row);
            }
            Assert.That(failures, Is.Empty, string.Join("\n", failures));
        }
    }
}
#endif
