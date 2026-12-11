using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Game.UI;
using Game.UI.CabDisplays;
using Game.UI.Navigation;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests
{
    public class NavGlyphCoverageTests
    {
        const string Polish = "ĄĆĘŁŃÓŚŹŻąćęłńóśźż";
        const string Punctuation = "Łódź – „Żółć” / O’Connor";

        static string Missing(string requested, string name)
        {
            foreach (char c in name)
                if (requested.IndexOf(c) < 0)
                    return $"U+{(int)c:X4} in {name}";
            return null;
        }

        static void CheckRequests(string name)
        {
            Assert.IsNull(Missing(NavText.Charset, name), "FullMapView / MiniMapView");
            Assert.IsNull(Missing(CabDisplayText.Charset, name), "NavLayout");
        }

        [Test]
        public void RemovedLetterReportsCodePointAndName()
        {
            string error = Missing(NavText.Charset.Replace("Ł", ""), "Łódź");
            TestContext.WriteLine(error);
            Assert.AreEqual("U+0141 in Łódź", error);
        }

        [Test]
        public void PolishNamesAfterCanonicalComposition()
        {
            // Composition here is a coverage precondition, not a runtime conversion.
            string decomposed = Polish.Normalize(NormalizationForm.FormD);
            Assert.AreNotEqual(Polish, decomposed);
            string composed = decomposed.Normalize(NormalizationForm.FormC);
            Assert.AreEqual(Polish, composed);
            CheckRequests(composed);
            CheckRequests(Punctuation);
        }

        [Serializable] class Graph { public Edge[] edges = null; }
        [Serializable] class Edge { public Attributes attrs = null; }
        [Serializable] class Attributes { public Value name = null; }
        [Serializable] class Value { public string v = null; }

        [Test]
        public void ExportedNamesAreCoveredAsRead()
        {
            string regions = Path.Combine(Application.dataPath, "..", "..", "Data", "Regions");
            if (!Directory.Exists(regions)) Assert.Ignore("Region exports unavailable in player");
            var names = new HashSet<string>();
            var chars = new SortedSet<char>();
            foreach (string dir in Directory.GetDirectories(regions))
            {
                string path = Path.Combine(dir, "roads.graph.json");
                if (!File.Exists(path)) continue;
                foreach (var edge in JsonUtility.FromJson<Graph>(File.ReadAllText(path)).edges)
                {
                    string name = edge.attrs?.name?.v;
                    if (string.IsNullOrEmpty(name) || !names.Add(name)) continue;
                    CheckRequests(name);
                    chars.UnionWith(name);
                }
            }
            Assert.IsNotEmpty(names);
            TestContext.WriteLine($"{names.Count} names, {chars.Count} characters");
        }

        [TestCase("FullMapView", NavText.Charset, 22)]
        [TestCase("MiniMapView", NavText.Charset, 19)]
        [TestCase("NavLayout", CabDisplayText.Charset, 32)]
        public void DefaultFontSuppliesRequestedGlyphs(string screen, string requested, int px)
        {
            Font font = UiFonts.Default;
            Assert.IsNotNull(font);
            font.RequestCharactersInTexture(requested, px, FontStyle.Normal);
            foreach (string name in new[] { Polish, Punctuation, "Kamieńskiego \"Huzar\"", "George'a", "Wünschego" })
                foreach (char c in name)
                    Assert.IsTrue(font.GetCharacterInfo(c, out _, px, FontStyle.Normal),
                        $"{screen} {font.name} {px}px U+{(int)c:X4} in {name}");
        }
    }
}
