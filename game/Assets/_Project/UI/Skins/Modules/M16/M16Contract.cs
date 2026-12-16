using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Game.UI.Skins.M16
{
    public static class M16Contract
    {
        public static VisualElement Create(Skin skin, string page, Func<string, VisualTreeAsset> load = null)
        {
            load ??= path => Resources.Load<VisualTreeAsset>(path);
            string file = "M16/" + page;
            var asset = load(skin.Root + file);
            if (!asset) asset = load("Skins/dysp/" + file);
            if (!asset) throw new FormatException(file);
            var view = asset.CloneTree();
            foreach (var sheet in new[] { "variables", "style", "M16/panel" })
            {
                var style = Resources.Load<StyleSheet>(skin.Root + sheet);
                if (!style) style = Resources.Load<StyleSheet>("Skins/dysp/" + sheet);
                if (!style) throw new FormatException(sheet);
                view.styleSheets.Add(style);
            }
            Skin.Require<Button>(view, "back");
            switch (page)
            {
                case "siec":
                    Skin.Require<Label>(view, "data-polaczenie");
                    Skin.Require<Label>(view, "data-uczestnicy");
                    Skin.Require<Button>(view, "action-dolacz");
                    Skin.Require<Button>(view, "action-wyjdz");
                    break;
                case "wojewodztwa":
                    Skin.Require<Label>(view, "data-regiony");
                    Skin.Require<Label>(view, "data-dostep");
                    Skin.Require<Button>(view, "action-wybierz-na-mapie");
                    Skin.Require<VisualElement>(view, "m16-choices");
                    break;
                case "cel-przychodu":
                    Skin.Require<Label>(view, "data-cel-pln");
                    Skin.Require<Label>(view, "data-wykonanie");
                    Skin.Require<Button>(view, "action-ustaw");
                    Skin.Require<Button>(view, "action-zmien");
                    Skin.Require<TextField>(view, "amount");
                    Skin.Require<Label>(view, "feedback");
                    break;
                case "fracht-powrotny":
                    Skin.Require<Label>(view, "data-oddzial");
                    Skin.Require<Label>(view, "data-zwroty");
                    Skin.Require<Label>(view, "data-marza");
                    Skin.Require<Button>(view, "action-porownaj");
                    Skin.Require<Button>(view, "action-przyjmij");
                    Skin.Require<VisualElement>(view, "m16-choices");
                    break;
                default: throw new FormatException(page);
            }
            return view;
        }
    }
}
