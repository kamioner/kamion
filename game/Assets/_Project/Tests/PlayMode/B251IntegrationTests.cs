using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using Game.Telemetry;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Game.Tests
{
    public sealed class B251IntegrationTests
    {
        Scene original, route, neighbour;
        GameObject host;
        string directory;

        // Inject load notifications without replacing the PlayMode runner's scene.
        // The recorder samples actual Update frames and writes both files itself.
        void Call(string method, params object[] args)
        {
            var recorder = host.GetComponent<PcFrameMetricsRecorder>();
            var callback = recorder.GetType().GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(callback, Is.Not.Null, method);
            callback.Invoke(recorder, args);
        }

        [UnityTest]
        public IEnumerator AdditiveNeighbourKeepsDrivingIndexUntilNextSingleLoad()
        {
            original = SceneManager.GetActiveScene();
            directory = Path.Combine(Application.temporaryCachePath, Path.GetRandomFileName());
            host = new GameObject(nameof(B251IntegrationTests));
            host.AddComponent<PcFrameMetricsRecorder>();
            Call("Configure", new PcMetricsOptions {
                OutputDirectory = directory, Start = PcMetricsStart.Boot,
                QuitWhenDone = false, Screenshot = false
            });
            yield return null;
            yield return null;

            route = SceneManager.CreateScene("World_B251_High");
            Assert.IsTrue(SceneManager.SetActiveScene(route));
            Call("OnSceneLoaded", route, LoadSceneMode.Single);
            yield return null;
            yield return null;
            yield return null;

            neighbour = SceneManager.CreateScene("World_B251_next_High");
            Call("OnSceneLoaded", neighbour, LoadSceneMode.Additive);
            yield return null;
            yield return null;
            yield return null;
            int seamFrame = Time.frameCount;
            Assert.AreEqual(route, SceneManager.GetActiveScene());
            yield return null;

            Assert.IsTrue(SceneManager.SetActiveScene(neighbour));
            Call("OnSceneLoaded", neighbour, LoadSceneMode.Single);
            yield return null;
            yield return null;
            yield return null;
            Call("Finish", "test", -1);

            var run = JsonUtility.FromJson<PcFrameMetricsRecorder.RunJson>(
                File.ReadAllText(Path.Combine(directory, "run.json")));
            Assert.AreEqual(original.name, run.initialScene);
            CollectionAssert.AreEqual(new[] { route.name, neighbour.name }, run.loads.Select(l => l.scene));

            var csv = File.ReadAllLines(Path.Combine(directory, "frames.csv"));
            var header = csv[0].Split(',');
            int scene = System.Array.IndexOf(header, "scene");
            int frame = System.Array.IndexOf(header, "frame");
            var rows = csv.Skip(1).Select(line => line.Split(',')).ToArray();
            Assert.AreEqual("0", rows.First()[scene]);
            Assert.AreEqual("1", rows.Single(row => int.Parse(row[frame]) == seamFrame)[scene]);
            Assert.AreEqual("2", rows.Last()[scene]);
        }

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            if (host) Object.Destroy(host);
            if (original.isLoaded) SceneManager.SetActiveScene(original);
            if (neighbour.isLoaded) yield return SceneManager.UnloadSceneAsync(neighbour);
            if (route.isLoaded) yield return SceneManager.UnloadSceneAsync(route);
            yield return null;
            if (Directory.Exists(directory)) Directory.Delete(directory, true);
        }
    }
}
