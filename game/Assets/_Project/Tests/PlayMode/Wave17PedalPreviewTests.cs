#if UNITY_EDITOR
using Game.Vehicle.Runtime;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Game.Tests
{
    static class Wave17LabCapture
    {
        [InitializeOnLoadMethod]
        static void Install()
        {
            if (System.Environment.GetEnvironmentVariable("WAVE17_PEDAL_QA") != "1") return;
            EditorSceneManager.sceneOpened += (scene, mode) =>
            {
                if (scene.name != "DrivingLab") return;
                foreach (var body in Object.FindObjectsByType<VehicleBody>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                    if (body.Data == null) body.SetDataForBuilder(VehicleDataAsset.LoadDefault());
            };
        }
    }
}
#endif
