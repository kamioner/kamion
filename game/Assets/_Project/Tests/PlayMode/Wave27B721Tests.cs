using System.Collections;
using System.IO;
using FormattableString = System.FormattableString;
using System.Linq;
using Game.Gameplay;
using Game.UI.Skins;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Game.Tests
{
    public class Wave27B721Tests
    {
        // WORKING_VALUE: rozmiary w pikselach, nazwy, pozycje i tolerancja pomiaru.
        const int Height = 720;
        const float Epsilon = 1f;
        const string Prefix = "Spółdzielnia Przewozowa Żółty Żuraw — Oddział ";
        static CompanyDirectory.Gate Gate(string id, string suffix) =>
            new CompanyDirectory.Gate("proba", id, "brama", Prefix + suffix, 0, 0, 0);

        static Label Field(VisualElement parent, Skin skin, string text, bool value)
        {
            var label = new Label(text) { focusable = value, tabIndex = value ? 0 : -1 };
            label.style.fontSize = skin.Data.size;
            label.style.color = value ? skin.Ink : skin.Muted;
            label.style.whiteSpace = WhiteSpace.Normal;
            label.style.flexShrink = 0;
            label.style.marginTop = skin.Data.gap;
            if (value)
            {
                label.style.backgroundColor = skin.Row;
                label.RegisterCallback<FocusInEvent>(_ => label.style.color = skin.Accent);
                label.RegisterCallback<FocusOutEvent>(_ => label.style.color = skin.Ink);
            }
            parent.Add(label);
            return label;
        }

        static void NextField(VisualElement source)
        {
            using var key = NavigationMoveEvent.GetPooled(NavigationMoveEvent.Direction.Next, EventModifiers.None);
            key.target = source;
            source.SendEvent(key);
        }

        static void Save(RenderTexture target, string path)
        {
            var old = RenderTexture.active;
            var image = new Texture2D(target.width, target.height, TextureFormat.RGBA32, false);
            try
            {
                RenderTexture.active = target;
                image.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
                image.Apply();
                File.WriteAllBytes(path, image.EncodeToPNG());
            }
            finally
            {
                RenderTexture.active = old;
                Object.Destroy(image);
            }
        }

        [UnityTest]
        public IEnumerator SenderThenReceiver()
        {
            var output = Path.GetFullPath(Path.Combine(Application.dataPath, "../../artifacts/g27-nazwy-s25"));
            Directory.CreateDirectory(output);
            var results = Path.Combine(output, "bounds.tsv");
            File.WriteAllText(results, "skin\twidth\tswapped\tfield\tx\ty\tw\th\ttext\n");
            var first = Gate("a", "Łąki Śródmiejskie");
            var second = Gate("b", "Źródlana Przełęcz");
            foreach (var id in new[] { "dysp", "list" })
            {
                var skin = SkinCatalog.Items.Single(s => s.Info.id == id);
                float wideHeight = 0;
                foreach (int width in new[] { 840, 280 })
                {
                    var host = new GameObject("B721");
                    host.SetActive(false);
                    var settings = ScriptableObject.CreateInstance<PanelSettings>();
                    var target = new RenderTexture(width, Height, 24);
                    try
                    {
                        target.Create();
                        settings.targetTexture = target;
                        settings.scaleMode = PanelScaleMode.ConstantPixelSize;
                        settings.themeStyleSheet = Resources.Load<ThemeStyleSheet>("Skins/Runtime");
                        host.AddComponent<UIDocument>().panelSettings = settings;
                        host.SetActive(true);
                        var root = host.GetComponent<UIDocument>().rootVisualElement;
                        root.focusable = true;
                        root.tabIndex = -1;
                        root.style.backgroundColor = skin.Panel;
                        root.style.paddingLeft = root.style.paddingRight = skin.Data.gap;
                        var sender = Field(root, skin, "Nadawca", false);
                        var from = Field(root, skin, "", true);
                        var receiver = Field(root, skin, "Odbiorca", false);
                        var to = Field(root, skin, "", true);
                        var fields = new[] { sender, from, receiver, to };
                        foreach (bool swap in new[] { false, true })
                        {
                            from.text = (swap ? second : first).CompanyName;
                            to.text = (swap ? first : second).CompanyName;
                            yield return null;
                            yield return null;
                            root.Focus();
                            NextField(root);
                            yield return null;
                            Assert.AreSame(from, root.focusController.focusedElement, id + " pierwszy fokus");
                            NextField(from);
                            yield return null;
                            Assert.AreSame(to, root.focusController.focusedElement, id + " drugi fokus");
                            Save(target, Path.Combine(output, $"{id}-{width}-{swap}.png"));
                            var expected = new[] { "Nadawca", swap ? second.CompanyName : first.CompanyName,
                                "Odbiorca", swap ? first.CompanyName : second.CompanyName };
                            float bottom = 0;
                            for (int i = 0; i < fields.Length; i++)
                            {
                                var field = fields[i];
                                Rect r = field.worldBound;
                                File.AppendAllText(results, FormattableString.Invariant(
                                    $"{id}\t{width}\t{swap}\t{i}\t{r.x}\t{r.y}\t{r.width}\t{r.height}\t{field.text}\n"));
                                Assert.AreEqual(expected[i], field.text);
                                Assert.Greater(r.width, 0);
                                Assert.Greater(r.height, 0);
                                Assert.GreaterOrEqual(r.yMin, bottom);
                                Assert.GreaterOrEqual(r.xMin, 0);
                                Assert.LessOrEqual(r.xMax, width);
                                Assert.LessOrEqual(r.yMax, Height);
                                var size = field.MeasureTextSize(field.text, field.contentRect.width,
                                    VisualElement.MeasureMode.AtMost, 0, VisualElement.MeasureMode.Undefined);
                                Assert.Greater(size.y, 0);
                                Assert.LessOrEqual(size.y, field.contentRect.height + Epsilon);
                                Assert.IsFalse(field.isElided);
                                bottom = r.yMax;
                            }
                            if (!swap)
                            {
                                if (width == 840) wideHeight = from.worldBound.height;
                                else Assert.Greater(from.worldBound.height, wideHeight);
                            }
                            to.Blur();
                        }
                    }
                    finally
                    {
                        host.SetActive(false);
                        Object.Destroy(host);
                        Object.Destroy(settings);
                        Object.Destroy(target);
                    }
                    yield return null;
                }
            }
        }
    }
}

