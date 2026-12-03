using System.Collections;
using System.IO;
using System.Linq;
using Game.Gameplay;
using Game.Telemetry;
using Game.UI;
using Game.UI.Settings;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Game.Tests
{
    public class BootSceneTests
    {
        [UnityTest]
        public IEnumerator Boot_OpensKeyboardAndGamepadBindings()
        {
            SceneManager.LoadScene("Boot", LoadSceneMode.Single);
            yield return null;
            var boot = Object.FindAnyObjectByType<GameBootstrap>();
            Assert.IsNotNull(boot);
            Assert.IsNull(Object.FindAnyObjectByType<PcInputBridge>(), "Boot has no driving input bridge");
            var entry = boot.Menu.GetComponentsInChildren<Button>().Single(b => b.name == BootMenu.PcSettingsName);
            Assert.IsTrue(entry.interactable);
            entry.onClick.Invoke();
            var settings = Object.FindAnyObjectByType<PcSettingsPanel>();
            Assert.IsNotNull(settings);

            var camera = Camera.main;
            string captureDir = SettingsUiCapture.DirectoryFor("boot");
            RenderTexture capture = null;
            int mask = camera.cullingMask;
            InputBindingsPanel bindings = null;
            try
            {
                if (!string.IsNullOrEmpty(captureDir))
                {
                    int width = int.Parse(System.Environment.GetEnvironmentVariable("KAMION_CAPTURE_WIDTH") ?? "1920");
                    int height = int.Parse(System.Environment.GetEnvironmentVariable("KAMION_CAPTURE_HEIGHT") ?? "1080");
                    capture = new RenderTexture(width, height, 24);
                    camera.targetTexture = capture;
                    camera.cullingMask |= 1 << 5;
                    SettingsUiCapture.UseCamera(settings, camera);
                }

                FindButton(settings, PcSettingsTexts.Tabs[PcSettingsTexts.TabControls]).onClick.Invoke();
                yield return null;
                var link = FindButton(settings, PcSettingsTexts.ControlsBindings);
                Assert.IsTrue(link.interactable);
                if (capture != null) SettingsUiCapture.Save(camera, capture, Path.Combine(captureDir, "boot-sterowanie.png"));
                link.onClick.Invoke();
                bindings = Object.FindAnyObjectByType<InputBindingsPanel>();
                Assert.IsNotNull(bindings, "bindings can be opened before any drive");
                if (capture != null) SettingsUiCapture.UseCamera(bindings, camera);

                FindButton(bindings, "Klawiatura").onClick.Invoke();
                yield return null;
                Assert.IsTrue(bindings.GetComponentsInChildren<Text>().Any(t => t.text == "CZUŁOŚĆ KLAWIATURY"));
                AssertSteeringRows(bindings, 2, "Kierownica w lewo", "Kierownica w prawo");
                if (capture != null) CaptureBindings(bindings, camera, capture, captureDir, "klawiatura");
                StartThrottleRebind(bindings);
                AssertBindingsStatus(bindings, "Naciśnij klawisz (Backspace = anuluj)…");
                if (capture != null) CaptureBindings(bindings, camera, capture, captureDir, "klawiatura-nasluch");
                FindButton(bindings, "Pad").onClick.Invoke();
                yield return null;
                Assert.IsTrue(bindings.GetComponentsInChildren<Text>().Any(t => t.text == "CZUŁOŚĆ PADA"));
                AssertSteeringRows(bindings, 1, "Kierownica");
                if (capture != null) CaptureBindings(bindings, camera, capture, captureDir, "pad");
                StartThrottleRebind(bindings);
                AssertBindingsStatus(bindings, "Naciśnij przycisk pada (środkowy prawy przycisk = anuluj)…");
                if (capture != null) CaptureBindings(bindings, camera, capture, captureDir, "pad-nasluch");
                FindButton(bindings, "Zamknij").onClick.Invoke();
                yield return null;
                Assert.IsTrue(bindings == null && settings != null, "back to Boot settings");
            }
            finally
            {
                if (bindings != null) bindings.Close();
                if (settings != null) settings.Cancel();
                if (capture != null)
                {
                    camera.targetTexture = null;
                    camera.cullingMask = mask;
                    capture.Release();
                    Object.Destroy(capture);
                }
            }
        }

        static void StartThrottleRebind(InputBindingsPanel bindings)
        {
            var throttle = bindings.GetComponentsInChildren<Button>()
                .First(b => b.name == "Binding" && b.transform.parent.name == "Row Gaz");
            throttle.onClick.Invoke();
        }

        static void AssertBindingsStatus(InputBindingsPanel bindings, string expected)
        {
            var status = bindings.PanelRect.GetComponentsInChildren<Text>().Single(t => t.name == "Status");
            Assert.AreEqual(expected, status.text);
        }

        static void AssertSteeringRows(InputBindingsPanel bindings, int buttonsPerRow, params string[] expectedRows)
        {
            var buttons = bindings.GetComponentsInChildren<Button>().Where(b => b.name == "Binding");
            var steering = buttons.Where(b => b.transform.parent.name.StartsWith("Row Kierownica", System.StringComparison.Ordinal))
                .GroupBy(b => b.transform.parent.name);
            CollectionAssert.AreEqual(expectedRows.Select(row => $"Row {row}"), steering.Select(row => row.Key));

            var throttleLabel = buttons.First(b => b.transform.parent.name == "Row Gaz").GetComponentInChildren<Text>();
            foreach (var row in steering)
            {
                Assert.AreEqual(buttonsPerRow, row.Count(), row.Key);
                foreach (var button in row)
                {
                    var label = button.GetComponentInChildren<Text>();
                    Assert.AreEqual(throttleLabel.resizeTextMinSize, label.resizeTextMinSize, row.Key);
                    Assert.AreEqual(throttleLabel.resizeTextMaxSize, label.resizeTextMaxSize, row.Key);
                    Assert.GreaterOrEqual(label.rectTransform.rect.width, throttleLabel.rectTransform.rect.width, row.Key);
                }
            }
        }

        static void CaptureBindings(InputBindingsPanel bindings, Camera camera, RenderTexture capture, string directory, string tab)
        {
            SettingsUiCapture.Save(camera, capture, Path.Combine(directory, $"boot-przypisania-{tab}.png"));
            var canvas = bindings.GetComponent<Canvas>();
            Assert.AreEqual(capture.width, canvas.pixelRect.width);
            Assert.AreEqual(capture.height, canvas.pixelRect.height);
            var labels = bindings.GetComponentsInChildren<Button>().Where(b => b.name == "Binding")
                .Select(b => (row: b.transform.parent.name, label: b.GetComponentInChildren<Text>()));
            File.WriteAllLines(Path.Combine(directory, $"{tab}-font.tsv"),
                new[] { $"# canvas={canvas.pixelRect.size}, scale={canvas.scaleFactor}, quality={QualitySettings.names[QualitySettings.GetQualityLevel()]}",
                    "row\tcaption\tused_size\tmax_size\tmin_size\twidth\theight\tgenerated_visible" }
                .Concat(labels.Select(x => $"{x.row}\t{x.label.text}\t{x.label.cachedTextGenerator.fontSizeUsedForBestFit}\t{x.label.resizeTextMaxSize}\t{x.label.resizeTextMinSize}\t{x.label.rectTransform.rect.width}\t{x.label.rectTransform.rect.height}\t{x.label.cachedTextGenerator.characterCountVisible}")));
        }

        static Button FindButton(Component root, string label) =>
            root.GetComponentsInChildren<Button>().Single(b => b.GetComponentInChildren<Text>()?.text == label);

        [UnityTest]
        public IEnumerator Boot_StartsDiagnostics_WithoutErrors()
        {
            SceneManager.LoadScene("Boot", LoadSceneMode.Single);
            yield return null;
            Assert.IsNotNull(Object.FindAnyObjectByType<GameBootstrap>(), "GameBootstrap missing");
            var sampler = Object.FindAnyObjectByType<DiagnosticsSampler>();
            Assert.IsNotNull(sampler, "DiagnosticsSampler missing");
            Assert.IsNotNull(Object.FindAnyObjectByType<DiagnosticsOverlay>(), "DiagnosticsOverlay missing");

            float end = Time.realtimeSinceStartup + 2f;
            while (Time.realtimeSinceStartup < end) yield return null;

            var snap = sampler.Snapshot;
            Assert.Greater(snap.Frames.Samples, 10, "frame samples");
            Assert.Greater(snap.Frames.P50Ms, 0f);
            // Error/exception logs during the run fail the test automatically (Unity Test Framework).
        }
    }

    static class SettingsUiCapture
    {
        public static string DirectoryFor(string name)
        {
            string root = System.Environment.GetEnvironmentVariable("KAMION_SETTINGS_QA");
            if (string.IsNullOrEmpty(root)) return null;
            string dir = Path.Combine(root, name);
            Directory.CreateDirectory(dir);
            return dir;
        }

        public static void UseCamera(Component root, Camera camera)
        {
            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = camera;
            canvas.planeDistance = Mathf.Max(camera.nearClipPlane * 2f, 0.12f);
        }

        public static void Save(Camera camera, RenderTexture target, string path)
        {
            Canvas.ForceUpdateCanvases();
            camera.Render();
            var before = RenderTexture.active;
            var pixels = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
            try
            {
                RenderTexture.active = target;
                pixels.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
                File.WriteAllBytes(path, pixels.EncodeToPNG());
            }
            finally
            {
                RenderTexture.active = before;
                Object.Destroy(pixels);
            }
        }
    }
}
