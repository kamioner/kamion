using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using Game.UI.Skins;
using Game.UI.Skins.M12;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Game.Tests
{
    public sealed class Wave25B627Tests
    {
        const string Output = "../artifacts/g25-waluta-s25/kwit";

        [UnityTest]
        public IEnumerator CurrencyStaysWithLastDigitAfterSkinChange()
        {
            // WORKING_VALUE: synthetic settlement, viewport and accessibility probes.
            var model = M12Model.Receipt(100m, 1234667.89m);
            Assert.AreEqual("-1 234 567,89 PLN", model.Result.Replace('\u00a0', ' ').Replace('\u202f', ' '));
            var original = SkinCatalog.Current.Info.id;
            var owner = new GameObject("B627");
            var settings = ScriptableObject.CreateInstance<PanelSettings>();
            var target = new RenderTexture(960, 900, 24);
            var failures = new List<string>();
            try
            {
                Directory.CreateDirectory(Output);
                File.WriteAllText(Output + "/wyniki.tsv", "skin\twidth\tfont\tcontrol\tdigitLine\tPLine\tdigitX\tPX\tsplit\tclipped\toverflowPx\n");
                settings.themeStyleSheet = Resources.Load<ThemeStyleSheet>("Skins/Runtime");
                settings.clearColor = true;
                settings.targetTexture = target;
                var document = owner.AddComponent<UIDocument>();
                document.panelSettings = settings;
                var host = document.rootVisualElement;
                SkinCatalog.Select("list", false);
                using var binder = new M12Binder(host, model);
                yield return null;
                foreach (var id in new[] { "dysp", "list" })
                {
                    var previous = host.Q<Label>("data-wynik");
                    SkinCatalog.Select(id, false);
                    yield return null;
                    var label = host.Q<Label>("data-wynik");
                    Assert.AreNotSame(previous, label);
                    Assert.AreEqual(model.Result, label.text);
                    var sheet = host.Q(className: "kwit");
                    foreach (var (width, font, control) in new[] {
                        (570, 30, false), (440, 30, false), (570, 42, false),
                        (440, 42, false), (570, 30, true) })
                    {
                        sheet.style.width = width;
                        label.style.fontSize = font;
                        if (control) label.text = model.Result.Substring(0, model.Result.Length - 4) + "\nPLN";
                        yield return null;
                        yield return null;
                        var bounds = label.worldBound;
                        yield return null;
                        Assert.AreEqual(bounds, label.worldBound);
                        Assert.AreEqual(width, sheet.worldBound.width, 1);
                        Assert.AreEqual(font, label.resolvedStyle.fontSize, 0.1);
                        var name = $"{id}-{width}-{font}" + (control ? "-control" : "");
                        Capture(target, label.parent.worldBound, name);
                        var (digit, p, clipped, overflow) = Measure(label, sheet);
                        bool split = digit.line != p.line;
                        File.AppendAllText(Output + "/wyniki.tsv",
                            $"{id}\t{width}\t{font}\t{control}\t{digit.line}\t{p.line}\t{digit.x}\t{p.x}\t{split}\t{clipped}\t{overflow}\n");
                        if (split != control || clipped || overflow > 0 || (!control && p.x <= digit.x))
                            failures.Add($"{name} split={split} clipped={clipped} overflow={overflow}px x={digit.x}/{p.x}");
                    }
                }
                Assert.IsEmpty(failures, string.Join("\n", failures));
            }
            finally
            {
                SkinCatalog.Select(original, false);
                Object.Destroy(owner);
                Object.Destroy(settings);
                Object.Destroy(target);
            }
        }

        // Unity 6000.3 exposes the laid-out TextCore glyphs only internally.
        const BindingFlags Flags = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
        static object Field(object obj, string name) => obj.GetType().GetField(name, Flags).GetValue(obj);

        static ((int line, float x) digit, (int line, float x) p, bool clipped, float overflow)
            Measure(Label label, VisualElement sheet)
        {
            var handle = typeof(TextElement).GetProperty("uitkTextHandle", Flags).GetValue(label);
            // Temporary TextInfo is shared across labels after repaint.
            handle.GetType().GetMethod("AddToPermanentCacheAndGenerateMesh", Flags).Invoke(handle, null);
            try { return ReadGlyphs(label, sheet, handle); }
            finally { handle.GetType().GetMethod("RemoveFromPermanentCache", Flags).Invoke(handle, null); }
        }

        static ((int line, float x) digit, (int line, float x) p, bool clipped, float overflow)
            ReadGlyphs(Label label, VisualElement sheet, object handle)
        {
            var info = handle.GetType().GetProperty("textInfo", Flags).GetValue(handle);
            var glyphs = (System.Array)Field(info, "textElementInfo");
            int p = label.text.LastIndexOf('P');
            Assert.GreaterOrEqual((int)Field(info, "characterCount"), p + 3);
            (int, float) Position(int i)
            {
                var glyph = glyphs.GetValue(i);
                Assert.AreEqual((int)label.text[i], System.Convert.ToInt32(Field(glyph, "character")));
                Assert.IsTrue((bool)Field(glyph, "isVisible"));
                return (System.Convert.ToInt32(Field(glyph, "lineNumber")), (float)Field(glyph, "origin"));
            }

            var rect = label.LocalToWorld(label.contentRect);
            var paper = sheet.worldBound;
            // xAdvance includes the trailing bearing. Check the actual panel boundary
            // separately from truncation within the label.
            float overflow = Mathf.Max(0, rect.xMax - paper.xMax, paper.xMin - rect.xMin,
                rect.yMax - paper.yMax, paper.yMin - rect.yMin);
            bool clipped = label.isElided || rect.xMin < 0 || rect.xMax > label.panel.visualTree.worldBound.xMax;
            for (int i = 0; i < p + 3; i++)
            {
                if (char.IsWhiteSpace(label.text[i])) continue;
                var (line, x) = Position(i);
                if (x < 0 || x >= rect.width) clipped = true;
                if (i > p) Assert.AreEqual(Position(p).Item1, line, "Split inside PLN");
            }
            return (Position(p - 2), Position(p), clipped, overflow);
        }

        static void Capture(RenderTexture target, Rect row, string name)
        {
            int top = Mathf.Max(0, Mathf.FloorToInt(row.yMin) - 6);
            int bottom = Mathf.Min(target.height, Mathf.CeilToInt(row.yMax) + 6);
            var crop = new Texture2D(target.width, bottom - top, TextureFormat.RGBA32, false);
            var active = RenderTexture.active;
            try
            {
                RenderTexture.active = target;
                crop.ReadPixels(new Rect(0, target.height - bottom, target.width, crop.height), 0, 0);
                File.WriteAllBytes($"{Output}/{name}.png", crop.EncodeToPNG());
            }
            finally
            {
                RenderTexture.active = active;
                Object.Destroy(crop);
            }
        }
    }
}
