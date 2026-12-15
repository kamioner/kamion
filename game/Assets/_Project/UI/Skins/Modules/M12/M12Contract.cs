using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Game.UI.Skins.M12
{
    public static class M12Contract
    {
        public static VisualElement Create(Skin skin, string page, Func<string, VisualTreeAsset> load = null)
        {
            load ??= path => Resources.Load<VisualTreeAsset>(path);
            string file = "M12/" + page;
            var asset = load(skin.Root + file);
            if (!asset) asset = load("Skins/dysp/" + file);
            if (!asset) throw new FormatException(file);
            var view = asset.CloneTree();
            foreach (var sheet in new[] { "variables", "style", "M12/panel" })
            {
                var style = Resources.Load<StyleSheet>(skin.Root + sheet);
                if (!style) style = Resources.Load<StyleSheet>("Skins/dysp/" + sheet);
                if (!style) throw new FormatException(sheet);
                view.styleSheets.Add(style);
            }
            switch (page)
            {
                case "kwit":
                    Skin.Require<Label>(view, "data-pln");
                    Skin.Require<Label>(view, "data-koszt");
                    Skin.Require<Label>(view, "data-wynik");
                    Skin.Require<Button>(view, "action-zamknij");
                    Skin.Require<Button>(view, "action-historia");
                    break;
                case "ocena-klienta":
                    Skin.Require<Label>(view, "data-uwagi");
                    Skin.Require<Label>(view, "data-liczba-wyplat");
                    Skin.Require<Button>(view, "action-dalej");
                    break;
                case "ladowanie":
                    Skin.Require<Label>(view, "data-region");
                    Skin.Require<Label>(view, "data-etap");
                    Skin.Require<Button>(view, "action-wroc-przy-bledzie");
                    break;
                case "streaming":
                    Skin.Require<Label>(view, "data-gotowosc-portalu");
                    Skin.Require<Button>(view, "action-czekaj-tylko-przy-blokadzie");
                    break;
                default: throw new ArgumentOutOfRangeException(nameof(page));
            }
            return view;
        }
    }
}
