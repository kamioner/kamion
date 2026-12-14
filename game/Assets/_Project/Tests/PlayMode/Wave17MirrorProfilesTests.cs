#if UNITY_EDITOR
using Game.Controls;
using Game.Gameplay;
using Game.Vehicle.Runtime;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

namespace Game.Tests
{
    static class MirrorProfilePreview
    {
        [InitializeOnLoadMethod]
        static void Register()
        {
            string mode = System.Environment.GetEnvironmentVariable("B341_PREVIEW");
            if (!Application.isBatchMode || (mode != "D" && mode != "R")) return;
            EditorSceneManager.sceneOpened += (scene, _) =>
            {
                if (scene.name != "DrivingLab") return;
                var lab = Object.FindAnyObjectByType<DrivingLabBootstrap>();
                if (!lab.vehicle || !lab.vehicle.Data)
                {
                    if (lab.vehicle) lab.vehicle.gameObject.SetActive(false);
                    var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                        "Assets/_Project/Vehicle/Runtime/Prefabs/Tractor4x2_Graybox.prefab");
                    lab.vehicle = Object.Instantiate(prefab).GetComponent<VehicleBody>();
                }
                // WORKING_VALUE
                var p = HudPrefsData.Defaults;
                p.MirrorYawOut = 1f;
                p.MirrorPitchDown = -1f;
                HudPreferences.OverrideForSession(p);
                RenderTextureMirror.AdjustYawOutDeg = p.MirrorYawOut;
                RenderTextureMirror.AdjustPitchDownDeg = p.MirrorPitchDown;
                Debug.Log($"B341 {mode} yaw={RenderTextureMirror.AdjustYawOutDeg} pitch={RenderTextureMirror.AdjustPitchDownDeg}");
            };
        }
    }
}
#endif
