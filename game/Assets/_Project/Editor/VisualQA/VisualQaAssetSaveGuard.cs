using System;
using System.Linq;
using Game.Editor.Build;
using UnityEditor;
using UnityEngine;

namespace Game.Editor.VisualQA
{
    // Keep the guard active for the whole QA process, including the save on editor shutdown.
    // Other batch entry points (including the region importer) use the normal save path.
    internal sealed class VisualQaAssetSaveGuard : AssetModificationProcessor
    {
        const string WorldDirectory = "Assets/_Generated/World/";
        const string ExecuteMethod = "Game.Editor.VisualQA.VisualQaRunner.RenderControlCameras";

        static readonly bool IsVisualQaBatch = Application.isBatchMode &&
            EditorTools.Arg("-executeMethod") == ExecuteMethod;

        static string[] OnWillSaveAssets(string[] paths)
        {
            if (!IsVisualQaBatch) return paths;

            return paths.Where(path =>
            {
                if (!path.StartsWith(WorldDirectory, StringComparison.OrdinalIgnoreCase)) return true;
                Debug.LogWarning($"[VISUALQA] Blocked save of imported world asset: {path}");
                return false;
            }).ToArray();
        }
    }
}
