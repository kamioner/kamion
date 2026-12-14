using System;
using System.Collections.Generic;
using System.IO;
using Game.UI.Skins;
using UnityEditor;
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
            var pending = new List<string>();
            foreach (string row in File.ReadLines("../docs/design/UI-INWENTARZ.md"))
            {
                if (!row.StartsWith("|") || row.StartsWith("|---") || row.StartsWith("|Ekran|")) continue;
                string name = row.Split('|')[1];
                if (name != "Pulpit" && name != "Oferty" && name != "Minimalny" && name != "Rozgrywka")
                    pending.Add(name);
            }
            Debug.Log($"Skórki {skins.Count}. Pozostałe widoki ({pending.Count}): " + string.Join(", ", pending));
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
