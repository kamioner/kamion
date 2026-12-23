using System;
using System.Collections.Generic;
using Game.UI.Navigation;
using Game.World.Streaming;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Game.Editor.Build
{
    public sealed class CargoCatalogBuildCheck : IPreprocessBuildWithReport
    {
        // Run before BuildInfoWriter mutates build metadata.
        public int callbackOrder => -110;

        public void OnPreprocessBuild(BuildReport report)
        {
            var cargo = ReadResource(CargoCatalogValidator.CatalogPath, JsonUtility.FromJson<NavTripsData>);
            var ordinary = ReadResource(NavTripsData.ResourcePath, JsonUtility.FromJson<NavTripsData>);
            var graph = ReadResource(TileGraph.ResourcePath, TileGraph.FromJson);
            var errors = new List<string>();
            var pending = new List<string>();
            CargoCatalogValidator.Validate(cargo, ordinary, graph, errors.Add, pending.Add);
            if (errors.Count > 0)
                throw new BuildFailedException("Cargo catalog:\n" + string.Join("\n", errors));
            if (pending.Count > 0)
                Debug.Log($"[BUILD] Cargo catalog: {pending.Count} pending survey or graph checks\n" +
                          string.Join("\n", pending));
        }

        static T ReadResource<T>(string path, Func<string, T> parse) where T : class
        {
            var asset = Resources.Load<TextAsset>(path);
            if (asset == null) throw new BuildFailedException($"Cargo catalog: missing resource '{path}'");
            try
            {
                return parse(asset.text) ?? throw new ArgumentException("expected a JSON object");
            }
            catch (Exception e)
            {
                throw new BuildFailedException($"Cargo catalog: cannot read '{path}': {e.Message}");
            }
        }
    }
}
