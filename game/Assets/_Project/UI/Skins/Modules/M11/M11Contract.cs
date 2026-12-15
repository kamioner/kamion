using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Game.UI.Skins.M11
{
    public static class M11Contract
    {
        internal static string[] Names(string page) => page switch
        {
            "rampa" => new[] { "action-koryguj", "data-kat", "data-metry", "data-obrys", "data-blokada" },
            "zaladunek" => new[] { "action-potwierdz", "data-manifest", "data-postep" },
            "czynnosci" => new[] { "action-wybierz", "data-dostepne-kroki", "data-przyczyna-blokady" },
            "rozladunek" => new[] { "action-rozladuj", "data-postojowy", "data-pozycja" },
            _ => throw new ArgumentOutOfRangeException(nameof(page))
        };

        public static void Validate(VisualElement tree, string page)
        {
            var names = Names(page);
            Skin.Require<Button>(tree, "back");
            Skin.Require<Button>(tree, names[0]);
            for (int i = 1; i < names.Length; i++) Skin.Require<Label>(tree, names[i]);
            if (page == "rampa") Skin.Require<Button>(tree, "action-zatrzymaj");
            if (page == "czynnosci")
            {
                Skin.Require<Button>(tree, "prev");
                Skin.Require<Button>(tree, "next");
            }
        }

        public static VisualElement Create(Skin skin, string page, Func<string, VisualTreeAsset> load = null)
        {
            load ??= path => Resources.Load<VisualTreeAsset>(path);
            string file = "M11/" + page;
            var asset = load(skin.Root + file);
            if (!asset) asset = load("Skins/dysp/" + file);
            if (!asset) throw new FormatException(file);
            var view = asset.CloneTree();
            Validate(view, page);
            foreach (string name in new[] { "variables", "style", "M11/panel" })
            {
                var sheet = Resources.Load<StyleSheet>(skin.Root + name);
                if (!sheet) sheet = Resources.Load<StyleSheet>("Skins/dysp/" + name);
                if (!sheet) throw new FormatException(name);
                view.styleSheets.Add(sheet);
            }
            return view;
        }
    }
}
