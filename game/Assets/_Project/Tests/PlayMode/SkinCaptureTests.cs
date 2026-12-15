using System.Collections;
using System.IO;
using Game.UI.Driving;
using Game.UI.Settings;
using Game.UI.Skins;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Game.Tests
{
    public sealed class SkinCaptureTests
    {
        const int W = 1920, H = 1080;
        Camera camera;
        RenderTexture frame;
        RenderTexture layer;

        static Texture2D Read(RenderTexture source)
        {
            var previous = RenderTexture.active;
            RenderTexture.active = source;
            var image = new Texture2D(W, H, TextureFormat.RGBA32, false);
            image.ReadPixels(new Rect(0, 0, W, H), 0, 0);
            image.Apply();
            RenderTexture.active = previous;
            return image;
        }

        IEnumerator Capture(string path, bool toolkit = false)
        {
            if (toolkit)
            {
                var document = GameObject.Find("Dispatch").GetComponent<UnityEngine.UIElements.UIDocument>();
                document.panelSettings.targetTexture = layer;
            }
            for (int i = 0; i < 12; i++) yield return null;
            Canvas.ForceUpdateCanvases();
            camera.Render();
            var image = Read(frame);
            if (toolkit)
            {
                var overlay = Read(layer);
                var pixels = image.GetPixels32();
                var ui = overlay.GetPixels32();
                int opaque = 0;
                for (int i = 0; i < pixels.Length; i++)
                {
                    if (ui[i].a == 0) continue;
                    opaque++;
                    pixels[i] = Color32.Lerp(pixels[i], ui[i], ui[i].a / 255f);
                    pixels[i].a = 255;
                }
                Object.Destroy(overlay);
                Assert.Greater(opaque, 0, "Empty UI Toolkit render");
                image.SetPixels32(pixels);
                image.Apply();
            }
            File.WriteAllBytes(path, image.EncodeToPNG());
            Object.Destroy(image);
        }

        [UnityTest]
        public IEnumerator LivePanels()
        {
            var dir = System.Environment.GetEnvironmentVariable("KAMION_SKIN_CAPTURE");
            if (string.IsNullOrEmpty(dir)) yield break;
            Directory.CreateDirectory(dir);
            yield return SceneManager.LoadSceneAsync("DrivingLab");
            for (int i = 0; i < 15; i++) yield return null;
            var hud = Object.FindAnyObjectByType<DrivingHud>();
            Assert.NotNull(hud);
            camera = Object.FindAnyObjectByType<Game.Gameplay.DrivingLabBootstrap>().mainCamera;
            frame = RenderTexture.GetTemporary(W, H, 24);
            layer = RenderTexture.GetTemporary(W, H, 24, RenderTextureFormat.ARGB32);
            camera.targetTexture = frame;
            camera.cullingMask |= 1 << 5;
            var canvas = hud.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = camera;
            canvas.planeDistance = camera.nearClipPlane + 0.1f;
            hud.OverrideDesktop(true);
            var original = SkinCatalog.Current.Info.id;
            try
            {
                foreach (string id in new[] { "dysp", "list" })
                {
                    SkinCatalog.Select(id, false);
                    string prefix = Path.Combine(dir, id + "-");
                    yield return Capture(prefix + "hud.png");
                    var model = new DispatchModel();
                    model.Sync(System.Array.Empty<string>(), System.Array.Empty<string>(), null,
                        "Plac treningowy", null);
                    using (var board = new DispatchBoard(model, () => { }))
                    {
                        yield return Capture(prefix + "baza.png", true);
                        board.ShowOffers();
                        yield return Capture(prefix + "oferty.png", true);
                    }
                    var settings = PcSettingsPanel.Create(camera);
                    settings.ShowTab(PcSettingsTexts.TabGameplay);
                    yield return Capture(prefix + "ustawienia.png");
                    settings.Cancel();
                    yield return null;
                }
            }
            finally
            {
                SkinCatalog.Select(original, false);
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                camera.targetTexture = null;
                RenderTexture.ReleaseTemporary(layer);
                RenderTexture.ReleaseTemporary(frame);
            }
        }
    }
}
