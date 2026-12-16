using System.Collections;
using System.IO;
using System.Linq;
using Game.Cameras;
using Game.Controls;
using Game.UI.Driving;
using Game.UI.Skins;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Game.Tests
{
    public sealed class Wave25B630Tests
    {
        // Set KAMION_B630_CAPTURE to a directory with before-{lighting}/cab-driver.png.
        [UnityTest]
        public IEnumerator ParkingBrakeOnFrozenCab()
        {
            string dir = System.Environment.GetEnvironmentVariable("KAMION_B630_CAPTURE");
            string original = SkinCatalog.Current.Info.id;
            bool parking = DrivingHud.QaParkingBrakeTile;
            var camera = new GameObject("B630").AddComponent<Camera>();
            var target = RenderTexture.GetTemporary(1920, 1080, 24, RenderTextureFormat.ARGB32);
            var frame = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
            DrivingHud hud = null;
            try
            {
                camera.targetTexture = target;
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.cullingMask = ~0; // Canvas root and its UI children
                SkinCatalog.Select("dysp", false);
                DrivingHud.QaParkingBrakeTile = true;
                hud = DrivingHud.Create(camera, new DrivingHudContext { CameraModeOverride = () => CameraMode.Cab });
                hud.OverrideScreen(new Vector2(target.width, target.height),
                    new Rect(0, 0, target.width, target.height), 0, true);
                var bg = new GameObject("FrozenCab", typeof(RawImage)).GetComponent<RawImage>();
                bg.gameObject.layer = 5;
                bg.transform.SetParent(hud.transform, false);
                bg.transform.SetAsFirstSibling();
                bg.rectTransform.anchorMin = Vector2.zero;
                bg.rectTransform.anchorMax = Vector2.one;
                bg.rectTransform.offsetMin = bg.rectTransform.offsetMax = Vector2.zero;
                bg.texture = frame;
                bg.enabled = !string.IsNullOrEmpty(dir);
                yield return null;
                var strip = hud.GetComponentsInChildren<Image>(true).Single(i => i.name == "DesktopStrip");
                var tile = hud.GetComponentsInChildren<Image>().Single(i => i.name == "Warning0");
                var label = tile.GetComponentInChildren<Text>();
                var corners = new Vector3[4];
                Vector3[] first = null;
                var initial = strip.color;
                Assert.AreEqual(SkinCatalog.Current.Panel, initial);
                foreach (string light in bg.enabled ? new[] { "lowsun", "night" } : new[] { "fixture" })
                {
                    if (bg.enabled)
                    {
                        Assert.IsTrue(frame.LoadImage(File.ReadAllBytes(Path.Combine(dir, "before-" + light, "cab-driver.png"))));
                        Assert.AreEqual(target.width, frame.width);
                        Assert.AreEqual(target.height, frame.height);
                    }
                    foreach (string id in new[] { "dysp", "list" })
                    {
                        SkinCatalog.Select(id, false);
                        yield return null;
                        yield return null;
                        Assert.AreEqual(id, SkinCatalog.Current.Info.id);
                        Assert.AreEqual(SkinCatalog.Current.Panel, strip.color);
                        if (id == "list") Assert.AreNotEqual(initial, strip.color);
                        Assert.IsTrue(label.isActiveAndEnabled);
                        Assert.AreEqual(HudTexts.Warning(HudWarning.ParkingBrake), label.text);
                        Assert.AreEqual(label.text.Length, label.cachedTextGenerator.characterCountVisible);
                        tile.rectTransform.GetWorldCorners(corners);
                        for (int i = 0; i < corners.Length; i++)
                        {
                            corners[i] = camera.WorldToScreenPoint(corners[i]);
                            Assert.That(corners[i].x, Is.InRange(0f, (float)target.width));
                            Assert.That(corners[i].y, Is.InRange(0f, (float)target.height));
                            if (first != null) Assert.Less(Vector3.Distance(first[i], corners[i]), 0.1f);
                        }
                        first ??= (Vector3[])corners.Clone();
                        if (!bg.enabled) continue;
                        string path = Path.Combine(dir, light + "-" + id);
                        var ink = Save(camera, target, corners, path + ".png");
                        label.enabled = false;
                        yield return null;
                        var blank = Save(camera, target, corners, path + "-blank.png");
                        Assert.IsTrue(ink.Where((pixel, index) => !pixel.Equals(blank[index])).Any(),
                            "Warning glyphs missing from render");
                        label.enabled = true;
                        Debug.Log($"B630 {light} {id} {label.text} {corners[0]} {corners[2]}");
                    }
                }
            }
            finally
            {
                DrivingHud.QaParkingBrakeTile = parking;
                SkinCatalog.Select(original, false);
                if (hud) Object.Destroy(hud.gameObject);
                camera.targetTexture = null;
                Object.Destroy(camera.gameObject);
                Object.Destroy(frame);
                RenderTexture.ReleaseTemporary(target);
            }
        }

        static Color[] Save(Camera camera, RenderTexture target, Vector3[] corners, string path)
        {
            Canvas.ForceUpdateCanvases();
            camera.Render();
            var previous = RenderTexture.active;
            var image = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
            try
            {
                RenderTexture.active = target;
                image.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
                File.WriteAllBytes(path, image.EncodeToPNG());
                var size = corners[2] - corners[0];
                return image.GetPixels(Mathf.RoundToInt(corners[0].x), Mathf.RoundToInt(corners[0].y),
                    Mathf.RoundToInt(size.x), Mathf.RoundToInt(size.y));
            }
            finally
            {
                RenderTexture.active = previous;
                Object.Destroy(image);
            }
        }
    }
}
