using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Game.UI.Skins.M09
{
    public static class Contract
    {
        static readonly string[] Files = { "telefon", "zdarzenia-drogowe", "postoj", "trening" };
        internal static readonly string[][] Labels =
        {
            new[] { "data-skret", "data-pedaly", "data-bieg" },
            new[] { "data-kolejka", "data-zator", "data-objazd" },
            new[] { "data-miejsce", "data-czas" },
            new[] { "data-sprzeglo", "data-cofanie" }
        };
        internal static readonly string[][] Buttons =
        {
            new[] { "action-dotknij", "action-przytrzymaj", "action-hamulec" },
            new[] { "action-czekaj", "action-zmien-trase" },
            new[] { "action-odpocznij", "action-wznow" },
            new[] { "action-powtorz" }
        };

        public static VisualElement Create(Skin skin, Page page, Func<string, VisualTreeAsset> load = null)
        {
            load ??= path => Resources.Load<VisualTreeAsset>(path);
            string file = "M09/" + Files[(int)page];
            var template = load(skin.Root + file);
            if (!template) template = load("Skins/dysp/" + file);
            if (!template) throw new FormatException(file);
            var view = template.CloneTree();
            Skin.Require<Label>(view, "status");
            Skin.Require<Button>(view, "back");
            foreach (var name in Labels[(int)page]) Skin.Require<Label>(view, name);
            foreach (var name in Buttons[(int)page]) Skin.Require<Button>(view, name);
            foreach (string name in new[] { "variables", "style", "M09/panel" })
            {
                var sheet = Resources.Load<StyleSheet>(skin.Root + name);
                if (!sheet) sheet = Resources.Load<StyleSheet>("Skins/dysp/" + name);
                if (!sheet) throw new FormatException(name);
                view.styleSheets.Add(sheet);
            }
            view.StretchToParentSize();
            view.pickingMode = PickingMode.Ignore;
            return view;
        }
    }
}
