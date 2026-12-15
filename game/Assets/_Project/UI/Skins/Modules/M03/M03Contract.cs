using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Game.UI.Skins.M03
{
    public static class M03Contract
    {
        public static VisualElement Create(Skin skin, string page, Func<string, VisualTreeAsset> load = null)
        {
            load ??= path => Resources.Load<VisualTreeAsset>(path);
            string file = "M03/" + page;
            var asset = load(skin.Root + file);
            if (!asset) asset = load("Skins/dysp/" + file);
            if (!asset) throw new FormatException(file);
            var view = asset.CloneTree();
            Validate(view, page);
            foreach (string sheet in new[] { "variables", "style", "M03/panel" })
            {
                var style = Resources.Load<StyleSheet>(skin.Root + sheet);
                if (!style) style = Resources.Load<StyleSheet>("Skins/dysp/" + sheet);
                if (!style) throw new FormatException(sheet);
                view.styleSheets.Add(style);
            }
            return view;
        }

        public static void Validate(VisualElement view, string page)
        {
            Skin.Require<Label>(view, "status");
            Skin.Require<Button>(view, "back");
            switch (page)
            {
                case "dzwiek":
                    Skin.Require<Toggle>(view, "data-gps");
                    Skin.Require<Slider>(view, "data-ui");
                    Skin.Require<Slider>(view, "data-kabina");
                    Skin.Require<Slider>(view, "data-plac");
                    Skin.Require<Button>(view, "action-wycisz");
                    Skin.Require<Button>(view, "action-reguluj");
                    break;
                case "sterowanie":
                    Skin.Require<Label>(view, "data-mysz");
                    Skin.Require<Slider>(view, "data-kamera");
                    Skin.Require<Slider>(view, "data-pad");
                    Skin.Require<Button>(view, "action-zmien-czulosc");
                    break;
                case "przypisania":
                    Skin.Require<Button>(view, "device");
                    Skin.Require<Label>(view, "target");
                    Skin.Require<Button>(view, "prev");
                    Skin.Require<Button>(view, "next");
                    Skin.Require<Label>(view, "data-nasluch");
                    Skin.Require<Label>(view, "data-konflikt");
                    Skin.Require<Label>(view, "data-utrata-pada");
                    Skin.Require<Button>(view, "action-przypisz");
                    Skin.Require<Button>(view, "action-anuluj");
                    break;
                case "kierownica":
                    Skin.Require<Label>(view, "data-osie");
                    Skin.Require<Label>(view, "data-pedaly");
                    Skin.Require<Label>(view, "data-strefy");
                    Skin.Require<Button>(view, "action-testuj-na-postoju");
                    break;
                default: throw new ArgumentOutOfRangeException(nameof(page));
            }
        }
    }
}
