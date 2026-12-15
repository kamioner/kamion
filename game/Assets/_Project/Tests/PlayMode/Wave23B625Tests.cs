using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using Game.UI;
using Game.UI.Skins;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace Game.Tests
{
    public sealed class Wave23B625Tests
    {
        const string Sample = "Łódź   Białystok   Żółkiewka   ąćęłńóśźż   ĄĆĘŁŃÓŚŹŻ";

        static IEnumerable<string> Missing(string skin, string face, string text, Func<char, bool> has)
        {
            foreach (string word in text.Split(' '))
                foreach (char c in word)
                    if (!has(c))
                        yield return $"{skin} / {face} / {word} / {c} U+{(int)c:X4}";
        }

        [Test]
        public void LostStrokeIsReportedWithTownAndCodePoint()
        {
            // WORKING_VALUE: synthetic loss in the same diagnostic path.
            CollectionAssert.AreEqual(new[] { "dysp / test / Łódź / Ł U+0141" },
                Missing("dysp", "test", "Łódź", c => c != 'Ł'));
        }

        static void Check(List<string> errors, string skin, string role, Font font)
        {
            Assert.IsNotNull(font, $"{skin} / {role}: brak źródła fontu");
            string face = role + " " + font.name;
            Assert.AreEqual(FontEngineError.Success, FontEngine.LoadFontFace(font, 32), skin + " / " + face);
            Debug.Log($"B625 {skin} / {face} / {FontEngine.GetFaceInfo().styleName}");
            errors.AddRange(Missing(skin, face, Sample, c => FontEngine.TryGetGlyphIndex(c, out uint index) && index != 0));
        }

        static void Capture(RenderTexture target, string name)
        {
            string dir = Environment.GetEnvironmentVariable("B625_SHOTS");
            if (string.IsNullOrEmpty(dir)) return;
            var old = RenderTexture.active;
            var image = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
            try
            {
                RenderTexture.active = target;
                image.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
                File.WriteAllBytes(Path.Combine(dir, name + ".png"), image.EncodeToPNG());
            }
            finally
            {
                RenderTexture.active = old;
                Object.Destroy(image);
            }
        }

        [UnityTest]
        public IEnumerator PolishLabelsSurviveRoundTrip()
        {
            string original = SkinCatalog.Current.Info.id;
            var errors = new List<string>();
            var go = new GameObject("B625");
            var panel = ScriptableObject.CreateInstance<PanelSettings>();
            // WORKING_VALUE: offscreen test viewport.
            var target = new RenderTexture(1200, 640, 24);
            try
            {
                target.Create();
                panel.targetTexture = target;
                panel.clearColor = true;
                var doc = go.AddComponent<UIDocument>();
                doc.panelSettings = panel;
                var root = doc.rootVisualElement;
                root.style.unityFont = UiFonts.Default;
                Label status = null;
                var regular = new Label(Sample);
                var strong = new Label(Sample);
                regular.style.unityFont = UiFonts.Default;
                strong.style.unityFont = UiFonts.Strong;
                int step = 0;
                foreach (string id in new[] { "dysp", "list", "dysp" })
                {
                    SkinCatalog.Select(id, false);
                    var skin = SkinCatalog.Current;
                    Assert.AreEqual(id, skin.Info.id);
                    root.Clear();
                    var tree = skin.Create("Base");
                    var slot = Skin.Require<Label>(tree, "status");
                    if (status == null)
                    {
                        status = slot;
                        status.text = Sample;
                    }
                    else
                    {
                        var parent = slot.parent;
                        parent.Insert(parent.IndexOf(slot), status);
                        slot.RemoveFromHierarchy();
                    }
                    status.parent.Add(regular);
                    status.parent.Add(strong);
                    root.Add(tree);
                    yield return null;
                    yield return null;
                    foreach (var label in new[] { status, regular, strong })
                    {
                        Assert.NotNull(label.panel, id);
                        Assert.AreEqual(Sample, label.text, id);
                        var style = label.resolvedStyle;
                        var def = style.unityFontDefinition;
                        var asset = def.fontAsset;
                        var font = asset ? asset.sourceFontFile : def.font ? def.font : style.unityFont;
                        string role = label == status ? "status" : label == regular ? "regular" : "strong";
                        Check(errors, id, role + " " + style.unityFontStyleAndWeight, font);
                    }
                    Check(errors, id, "Default", UiFonts.Default);
                    Check(errors, id, "Strong", UiFonts.Strong);
                    Capture(target, ++step + "-" + id);
                }
                Assert.IsEmpty(errors, string.Join("\n", errors));
            }
            finally
            {
                Object.Destroy(go);
                Object.Destroy(panel);
                Object.Destroy(target);
                SkinCatalog.Select(original, false);
            }
        }
    }
}
