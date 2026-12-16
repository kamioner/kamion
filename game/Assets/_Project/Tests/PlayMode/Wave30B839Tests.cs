using System.Collections;
using Game.Rendering;
using Game.UI.CabDisplays;
using Game.World;
using Game.World.Streaming;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Game.Tests
{
    public class Wave30B839Tests
    {
        Scene previous, main, east;
        LightingPreset dawn;

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            if (previous.isLoaded) SceneManager.SetActiveScene(previous);
            if (main.isLoaded) yield return SceneManager.UnloadSceneAsync(main);
            if (east.isLoaded) yield return SceneManager.UnloadSceneAsync(east);
            Object.Destroy(dawn);
            yield return null;
        }

        // WORKING_VALUE: synthetic metres, streaming thresholds, frame limit and sunrise angles.
        static TileData Tile(string id, int x, string other, string side) => new TileData
        {
            id = id, anchorX = x, xmin = x - 5, xmax = x + 5, ymin = -5, ymax = 5,
            worldMemoryMB = 1, neighbors = new[] { new NeighborData { id = other, side = side } }
        };

        Scene LoadEast(string id)
        {
            east = SceneManager.CreateScene("B839-east");
            var go = new GameObject(id);
            SceneManager.MoveGameObjectToScene(go, east);
            var root = go.AddComponent<WorldRegionRoot>();
            root.regionId = id;
            root.anchorX = 10;
            return east;
        }

        [UnityTest]
        public IEnumerator DawnMatchesStationaryCabAcrossBothRebases()
        {
            previous = SceneManager.GetActiveScene();
            main = SceneManager.CreateScene("B839-start");
            SceneManager.SetActiveScene(main);
            dawn = ScriptableObject.CreateInstance<LightingPreset>();
            dawn.sunElevationDeg = 1;
            dawn.sunAzimuthDeg = 80;
            var sky = new GameObject("B839 sun");
            sky.SetActive(false);
            var sun = sky.AddComponent<Light>();
            sun.type = LightType.Directional;
            var lighting = sky.AddComponent<EnvironmentLighting>();
            lighting.sun = sun;
            lighting.presets = new[] { dawn };
            sky.SetActive(true);

            var host = new GameObject("B839 cab");
            CabDisplayState Read(CabDisplaySource cab, string stage)
            {
                Assert.AreSame(lighting.sun, RenderSettings.sun);
                var state = new CabDisplayState();
                cab.Sample(null, null, false, null, host.transform, null, 0, ref state);
                Debug.Log($"B839 {stage} t=0 sun={(-sun.transform.forward).ToString("F7")} enabled={sun.enabled} minutes={state.ClockMinutes} night={state.Night}");
                return state;
            }

            var control = Read(new CabDisplaySource(), "control");
            var direction = -sun.transform.forward;
            bool enabled = sun.enabled;
            Assert.AreEqual(SolarClock.LocalMinutes(dawn.sunElevationDeg, dawn.sunAzimuthDeg), control.ClockMinutes);
            Assert.IsTrue(control.Night);
            var cab = new CabDisplaySource();
            var root = new GameObject("A").AddComponent<WorldRegionRoot>();
            root.regionId = "A";
            var graph = new TileGraph(new TileGraphData { tiles = new[] { Tile("A", 0, "B", "E"), Tile("B", 10, "A", "W") } });
            var stream = host.AddComponent<WorldStreamer>();
            stream.vehicle = host.transform;
            stream.decideIntervalS = 0;
            stream.rebaseInsideM = 1;
            stream.settings = new StreamingSettings { marginM = 12, currentHysteresisM = 0 };
            stream.Init(graph, 0, root, LoadEast);
            for (int step = 0; step <= 2; step++)
            {
                int tile = step % 2;
                string id = graph.Tiles[tile].id;
                for (int f = 0; f < 300 && stream.StateOf(id) != TileState.Ready; f++) yield return null;
                Assert.AreEqual(TileState.Ready, stream.StateOf(id));
                host.transform.position = stream.FrameOf(tile).position;
                yield return null;
                for (int f = 0; f < 300 && stream.RebaseCount < step; f++) yield return null;
                Assert.AreEqual(tile, stream.Policy.Current);
                Assert.AreEqual(step, stream.RebaseCount);
                var actual = Read(cab, $"{step}-{id}");
                Assert.AreEqual(direction, -sun.transform.forward);
                Assert.AreEqual(enabled, sun.enabled);
                Assert.AreEqual(control.ClockMinutes, actual.ClockMinutes);
                Assert.AreEqual(control.Night, actual.Night);
            }
        }
    }
}
