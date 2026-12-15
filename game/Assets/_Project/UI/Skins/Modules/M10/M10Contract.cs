using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Game.UI.Skins.M10
{
    public static class M10Contract
    {
        public static (string first, string second, string run, string other) Names(string page)
        {
            switch (page)
            {
                case "panel-techniczny": return ("data-telemetria", "data-scenariusz", "action-przelacz-nakładke", "back");
                case "przyjecie": return ("data-warunki", "data-miejsce", "action-przyjmij", "action-wroc");
                case "dojazd": return ("data-wjazd", "data-zatoka", "action-prowadz-do-rampy", "back");
                case "sprzeg": return ("data-id", "data-zatrzask", "action-polacz", "action-sprawdz");
                default: throw new ArgumentOutOfRangeException(nameof(page));
            }
        }

        public static VisualElement Create(Skin skin, string page, Func<string, VisualTreeAsset> load = null)
        {
            var n = Names(page);
            load ??= path => Resources.Load<VisualTreeAsset>(path);
            string file = "M10/" + page;
            var asset = load(skin.Root + file);
            if (!asset) asset = load("Skins/dysp/" + file);
            if (!asset) throw new FormatException(file);
            var view = asset.CloneTree();
            foreach (var sheet in new[] { "variables", "style", "M10/panel" })
            {
                var style = Resources.Load<StyleSheet>(skin.Root + sheet);
                if (!style) style = Resources.Load<StyleSheet>("Skins/dysp/" + sheet);
                if (!style) throw new FormatException(sheet);
                view.styleSheets.Add(style);
            }
            Skin.Require<Label>(view, n.first);
            Skin.Require<Label>(view, n.second);
            Skin.Require<Label>(view, "status");
            Skin.Require<Button>(view, n.run);
            Skin.Require<Button>(view, n.other);
            if (page == "sprzeg") Skin.Require<Button>(view, "back");
            return view;
        }
    }
}
