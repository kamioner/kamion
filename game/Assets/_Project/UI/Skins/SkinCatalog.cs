using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Game.UI.Skins
{
    [Serializable]
    public sealed class Manifest
    {
        public string id, title, fallback;
        public int version;
        public string[] required;
    }

    [Serializable]
    public sealed class Tokens
    {
        public string panel, ink, muted, accent, onAccent, row, button, font;
        public int size, gap, radius, speed, gear;
        public float opacity;
        public bool darkMap;

        public static Color Parse(string value)
        {
            if (string.IsNullOrEmpty(value) || value.Length != 7 || value[0] != '#' ||
                !ColorUtility.TryParseHtmlString(value, out var c))
                throw new FormatException("Kolor " + value);
            return c;
        }

        public string Uss()
        {
            if (size <= 0 || gap < 0 || radius < 0 || speed <= 0 || gear <= 0 ||
                !(opacity > 0 && opacity <= 1) || (font != "normal" && font != "bold"))
                throw new FormatException("Wymiary, krój lub krycie");
            foreach (var color in new[] { panel, ink, muted, accent, onAccent, row, button }) Parse(color);
            var p = (Color32)Parse(panel);
            string alpha = opacity.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture);
            return $".sheet {{ --panel: rgba({p.r}, {p.g}, {p.b}, {alpha}); --ink: {ink}; --muted: {muted}; " +
                $"--accent: {accent}; --on-accent: {onAccent}; --row: {row}; --button: {button}; " +
                $"--font: {font}; --size: {size}px; --gap: {gap}px; --radius: {radius}px; }}";
        }
    }

    public sealed class Skin
    {
        public readonly Manifest Info;
        public readonly Tokens Data;
        public readonly Color Panel, Ink, Muted, Accent, OnAccent, Row, Button;
        readonly Skin parent;
        readonly StyleSheet variables, style;
        public string Root => "Skins/" + Info.id + "/";

        public Skin(Manifest info, Skin fallback)
        {
            Info = info;
            parent = fallback;
            if (info.version != 1 || string.IsNullOrWhiteSpace(info.title) ||
                info.fallback != (parent?.Info.id ?? "") || info.required == null)
                throw new FormatException("Manifest " + info.id);
            Data = JsonUtility.FromJson<Tokens>(Load<TextAsset>("tokens").text);
            Data.Uss();
            Panel = Tokens.Parse(Data.panel) * new Color(1, 1, 1, Data.opacity);
            Ink = Tokens.Parse(Data.ink);
            Muted = Tokens.Parse(Data.muted);
            Accent = Tokens.Parse(Data.accent);
            OnAccent = Tokens.Parse(Data.onAccent);
            Row = Tokens.Parse(Data.row);
            Button = Tokens.Parse(Data.button);
            variables = Load<StyleSheet>("variables");
            style = Load<StyleSheet>("style");
            foreach (var view in new[] { "Base", "Offers", "Hud", "Settings" })
                if (Array.IndexOf(info.required, view) < 0) throw new FormatException(info.id + "/" + view);
            Require<Label>(Fragment("Departure"), "direction");
            Require<Label>(Fragment("Journey"), "goal");
            Create("Base");
            Create("Offers");
        }

        T Load<T>(string file) where T : UnityEngine.Object =>
            Resources.Load<T>(Root + file) ?? throw new FormatException(Root + file);

        public Sprite Icon(string name) => Resources.Load<Sprite>(Root + "Icons/" + name) ?? parent?.Icon(name);

        public VisualElement Fragment(string view)
        {
            var template = Resources.Load<VisualTreeAsset>(Root + view);
            if (!template && parent != null) template = parent.Load<VisualTreeAsset>(view);
            if (!template) throw new FormatException(Root + view);
            var tree = template.CloneTree();
            tree.styleSheets.Add(variables);
            tree.styleSheets.Add(Resources.Load<StyleSheet>("Skins/board"));
            tree.styleSheets.Add(style);
            return tree;
        }

        public VisualElement Create(string view)
        {
            var tree = Fragment(view);
            Require<Image>(tree, "yard");
            foreach (var field in new[] { "region", "clock" }) Require<Label>(tree, field);
            if (view == "Base")
            {
                Require<Image>(tree, "tractor");
                Require<Image>(tree, "trailer");
                foreach (var field in new[] { "truck", "coupling", "load", "fuel", "driving", "destination", "pickup" })
                    Require<Label>(tree, field);
            }
            else
            {
                Require<Image>(tree, "map");
                foreach (var field in new[] { "number", "kind", "from", "to", "freight", "end" })
                    Require<Label>(tree, field);
            }
            Require<Label>(tree, "status");
            Require<Button>(tree, "back");
            if (view == "Base") Require<Button>(tree, "offers");
            else
            {
                Require<ScrollView>(tree, "choices");
                Require<Button>(tree, "confirm");
            }
            return tree;
        }

        public static T Require<T>(VisualElement tree, string name) where T : VisualElement
        {
            var matches = tree.Query<VisualElement>(name).ToList();
            if (matches.Count != 1 || !(matches[0] is T element)) throw new FormatException(name);
            return element;
        }
    }

    public static class SkinCatalog
    {
        const string Key = "ui.skin";
        static List<Skin> items;
        static int index;
        public static event Action Changed;
        public static IReadOnlyList<Skin> Items => items ??= Discover(Debug.LogWarning);
        public static Skin Current => Items[index];
        public static int Index { get { _ = Items; return index; } }

        public static List<Skin> Discover(Action<string> report)
        {
            var found = new List<Skin>();
            var manifests = new List<Manifest>();
            foreach (var file in Resources.LoadAll<TextAsset>("Skins"))
            {
                if (file.name != "skin") continue;
                try
                {
                    var m = JsonUtility.FromJson<Manifest>(file.text);
                    if (string.IsNullOrEmpty(m.id) || Resources.Load<TextAsset>("Skins/" + m.id + "/skin") != file)
                        throw new FormatException("Katalog skórki " + m.id);
                    manifests.Add(m);
                }
                catch (Exception e) { report(e.Message); }
            }
            manifests.Sort((a,b) => string.CompareOrdinal(a.id,b.id));
            var root = manifests.Find(m => m.id == "dysp") ?? throw new FormatException("Brak dysp");
            found.Add(new Skin(root, null));
            foreach (var m in manifests)
                if (m != root)
                    try { found.Add(new Skin(m, found[0])); }
                    catch (Exception e) { report(m.id + " " + e.Message); }
            return found;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() { items = null; index = 0; Changed = null; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Restore() => Select(PlayerPrefs.GetString(Key, "dysp"), false);

        public static void Select(string id, bool save)
        {
            int target = 0;
            for (int i = 0; i < Items.Count; i++) if (Items[i].Info.id == id) target = i;
            if (save) { PlayerPrefs.SetString(Key, Items[target].Info.id); PlayerPrefs.Save(); }
            if (index == target) return;
            index = target;
            Changed?.Invoke();
        }
    }
}
