using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Game.UI.Skins.M17
{
    public static class M17Contract
    {
        internal static (string[] fields, string cycle, string submit) Names(string page) => page switch
        {
            M17Model.Plan => (new[] { "data-stanowiska", "data-kolejnosc", "data-chlodnia" },
                "next", "action-zapisz-objazd"),
            M17Model.Bay => (new[] { "data-strona", "data-obrys" },
                "next", "action-wybierz-stanowisko"),
            M17Model.Stop => (new[] { "data-wylot", "data-strona-wlewu", "data-maksymalny-koszt" },
                "next", "action-wskaz-stanowisko"),
            M17Model.Client => (new[] { "data-oddzialy", "data-daty-wizyt" },
                "action-filtruj", "action-pokaz-powrot"),
            _ => throw new ArgumentOutOfRangeException(nameof(page))
        };

        public static VisualElement Create(Skin skin, string page, Func<string, VisualTreeAsset> load = null)
        {
            var names = Names(page);
            load ??= path => Resources.Load<VisualTreeAsset>(path);
            var asset = load(skin.Root + "M17/" + page);
            if (!asset) asset = load("Skins/dysp/M17/" + page);
            if (!asset) throw new FormatException(page);
            var view = asset.CloneTree();
            view.styleSheets.Add(Resources.Load<StyleSheet>("Skins/board"));
            foreach (var file in new[] { "variables", "style", "M17/panel" })
            {
                var sheet = Resources.Load<StyleSheet>(skin.Root + file);
                if (!sheet) sheet = Resources.Load<StyleSheet>("Skins/dysp/" + file);
                if (!sheet) throw new FormatException(file);
                view.styleSheets.Add(sheet);
            }
            foreach (var field in names.fields) Skin.Require<Label>(view, field);
            Skin.Require<Button>(view, names.cycle);
            Skin.Require<Button>(view, names.submit);
            if (page == M17Model.Plan) Skin.Require<Button>(view, "action-dodaj-wizyte");
            return view;
        }
    }
}
