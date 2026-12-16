using System.Collections;
using System.IO;
using System.Linq;
using Game.UI.Driving;
using Game.Controls;
using Game.UI.Navigation;
using Game.UI.Settings;
using Game.UI.Skins;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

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

        IEnumerator Capture(string path, string toolkit = null)
        {
            if (toolkit != null)
            {
                var document = GameObject.Find(toolkit).GetComponent<UnityEngine.UIElements.UIDocument>();
                var old = RenderTexture.active;
                RenderTexture.active = layer;
                GL.Clear(true, true, Color.clear);
                RenderTexture.active = old;
                document.panelSettings.targetTexture = layer;
            }
            for (int i = 0; i < 12; i++) yield return null;
            Canvas.ForceUpdateCanvases();
            camera.Render();
            var image = Read(frame);
            if (toolkit != null)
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

        [UnityTest, Timeout(1800000)]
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
            var prefs = HudPreferences.Current;
            var strip = prefs;
            strip.Cab = CabHudMode.Strip;
            HudPreferences.OverrideForSession(strip);
            hud.OverrideDesktop(true);
            var nav = NavigationService.Install(hud.gameObject, null, null, null, "bialystok-industrial-c");
            Assert.IsTrue(nav.Ready);
            hud.Nav = nav;
            // Same control points as NavHudTests in the industrial region.
            var start = new Vector2(-1.7f, -897.8f);
            nav.SetPoseForTest(start, 270f, 0f);
            Assert.IsTrue(nav.SetPin(new Vector2(-172f, -298f)));
            nav.PlanToPin();
            nav.StepForTest(start, 270f, 0f, .05f);
            Assert.IsTrue(nav.Guidance.HasRoute);
            var mini = MiniMapView.Create(hud, nav);
            var trips = NavTripsData.LoadDefault().trips;
            nav.TripIds = System.Array.ConvertAll(trips, t => t.id);
            nav.TripLabels = System.Array.ConvertAll(trips, t => t.label);
            nav.CargoOfferStatus = "Plac treningowy · podgląd tras";
            string requested = null;
            nav.RequestTrip = id => requested = id;
            var map = FullMapView.Create(nav);
            map.OverrideScreen(new Vector2(W, H), new Rect(0, 0, W, H), 96);
            var original = SkinCatalog.Current.Info.id;
            try
            {
                foreach (string id in new[] { "dysp", "list" })
                {
                    SkinCatalog.Select(id, false);
                    string prefix = Path.Combine(dir, id + "-");
                    var stripRoot = hud.GetComponentsInChildren<Transform>(true).Single(t => t.name == "DesktopStrip");
                    var main = stripRoot.Find("MainRow");
                    Assert.NotNull(main.Find("Speed").GetComponent<UnityEngine.UI.Text>());
                    Assert.NotNull(main.Find("Gear").GetComponent<UnityEngine.UI.Text>());
                    mini.Relayout(true);
                    yield return null;
                    yield return Capture(prefix + "hud.png", "Journey");
                    GameObject.Find("Journey").GetComponent<UnityEngine.UIElements.UIDocument>().panelSettings.targetTexture = null;
                    map.Open();
                    map.DrawNow();
                    map.OpenBase();
                    yield return Capture(prefix + "baza.png", "Dispatch");
                    map.ShowOffers();
                    yield return null;
                    var board = GameObject.Find("Dispatch").GetComponent<UIDocument>().rootVisualElement;
                    var first = board.Q<ScrollView>("choices").Q<Button>();
                    using (var submit = NavigationSubmitEvent.GetPooled())
                    {
                        submit.target = first;
                        first.SendEvent(submit);
                    }
                    Assert.IsTrue(board.Q<Button>("confirm").enabledSelf, "Kurs wybrany bez wysyłania");
                    Assert.AreEqual(trips[0].label, board.Q<Label>("to").text);
                    yield return Capture(prefix + "oferty.png", "Dispatch");
                    Assert.IsNull(requested);
                    map.Close();
                    var settings = PcSettingsPanel.Create(camera);
                    settings.ShowTab(PcSettingsTexts.TabGameplay);
                    yield return Capture(prefix + "ustawienia.png");
                    var row = settings.GetComponentsInChildren<Transform>(true).Single(t => t.name == "Row Skórka");
                    Assert.NotNull(row.Find("Value").GetComponent<UnityEngine.UI.Text>());
                    Assert.NotNull(row.Find("−").GetComponent<UnityEngine.UI.Button>());
                    row.Find("+").GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
                    yield return null;
                    Assert.AreNotEqual(id, SkinCatalog.Current.Info.id);
                    settings.Cancel();
                    Assert.AreEqual(id, SkinCatalog.Current.Info.id);
                    yield return null;
                }
            }
            finally
            {
                map.Close();
                Object.Destroy(map.gameObject);
                HudPreferences.OverrideForSession(prefs);
                SkinCatalog.Select(original, false);
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                camera.targetTexture = null;
                RenderTexture.ReleaseTemporary(layer);
                RenderTexture.ReleaseTemporary(frame);
            }
        }
    }
}
