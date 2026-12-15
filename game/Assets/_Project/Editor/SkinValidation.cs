using System;
using System.Collections.Generic;
using System.IO;
using Game.UI.Skins;
using UnityEditor;
using UnityEngine.UIElements;
using UnityEngine;

namespace Game.Editor
{
    public static class SkinValidation
    {
        const string Root = "Assets/_Project/UI/Skins/Resources/Skins";

        [MenuItem("Kamion/UI/Generate skin variables")]
        public static void Generate()
        {
            foreach (var file in Directory.GetFiles(Root, "tokens.json", SearchOption.AllDirectories))
            {
                var tokens = JsonUtility.FromJson<Tokens>(File.ReadAllText(file));
                File.WriteAllText(Path.Combine(Path.GetDirectoryName(file), "variables.uss"), tokens.Uss() + "\n");
            }
            AssetDatabase.Refresh();
        }

        [MenuItem("Kamion/UI/Validate skins")]
        public static void Validate()
        {
            var errors = new List<string>();
            var skins = SkinCatalog.Discover(errors.Add);
            foreach (var skin in skins)
            {
                string path = Path.Combine(Root, skin.Info.id, "variables.uss");
                if (File.ReadAllText(path).Trim() != skin.Data.Uss()) errors.Add(path + " wymaga regeneracji");
            }
            if (skins.Count != Directory.GetFiles(Root, "skin.json", SearchOption.AllDirectories).Length)
                errors.Add("Nie wszystkie manifesty są dostępne");
            var inventory = new HashSet<string>();
            foreach (string row in File.ReadLines("../docs/design/UI-INWENTARZ.md"))
                if (row.StartsWith("|") && !row.StartsWith("|---") && !row.StartsWith("|Ekran|"))
                    inventory.Add(row.Split('|')[1]);

            var pending = new List<string>();
            var paths = new HashSet<string>();
            foreach (string row in File.ReadLines("../docs/design/UI-KONTRAKTY.txt"))
            {
                var c = row.Split('|');
                if (c.Length != 5 || !inventory.Remove(c[0]) || !paths.Add(c[1]))
                    throw new FormatException(row);
                bool canvas = c[2] == "canvas";
                bool future = c[2] == "pending";
                if (future) pending.Add(c[0]);
                if (!canvas && !future && c[2] != "uxml") errors.Add(c[0]);
                foreach (var skin in skins)
                {
                    if (!future && Array.IndexOf(skin.Info.required, c[1]) < 0)
                        errors.Add(skin.Info.id + "/" + c[1]);
                    if (canvas) continue; // Runtime Canvas bindings are exercised by SkinCaptureTests.
                    string path = Root + "/" + skin.Info.id + "/" + c[1] + ".uxml";
                    if (!File.Exists(path)) path = Root + "/dysp/" + c[1] + ".uxml";
                    if (future && !File.Exists(path)) continue;
                    var asset = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(path);
                    if (!asset) { errors.Add(path); continue; }
                    var root = asset.CloneTree();
                    foreach (string field in c[3].Split(',')) Skin.Require<VisualElement>(root, field);
                    foreach (string action in c[4].Split(',')) Skin.Require<Button>(root, action);
                }
            }
            foreach (string name in inventory) errors.Add("Brak kontraktu " + name);
            Debug.Log($"Skórki {skins.Count}, kontrakty {paths.Count}. Pozostałe widoki ({pending.Count}): " +
                string.Join(", ", pending));
            if (errors.Count != 0) throw new FormatException(string.Join("\n", errors));

            var model = new DispatchModel();
            string selected = null;
            model.Sync(new[] { "a" }, new[] { "A" }, null, "", id => selected = id);
            model.Select("a");
            if (!model.Confirm() || selected != "a" || model.Confirm()) throw new InvalidOperationException("Wybór oferty");
            model.Select("a");
            model.Sync(Array.Empty<string>(), Array.Empty<string>(), null, "", id => selected = id);
            if (model.Confirm()) throw new InvalidOperationException("Oferta wygasła");
        }
    }
}
