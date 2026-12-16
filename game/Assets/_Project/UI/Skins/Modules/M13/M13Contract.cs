using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Game.UI.Skins.M13
{
    public sealed class M13Contract
    {
        public readonly VisualElement View;
        public readonly Label[] Fields;
        public readonly Button[] Actions;

        public M13Contract(Skin skin, string page, Func<string, VisualTreeAsset> load = null)
        {
            string path = "M13/" + page;
            load ??= key => Resources.Load<VisualTreeAsset>(key);
            var asset = load(skin.Root + path);
            if (!asset) asset = load("Skins/dysp/" + path);
            if (!asset) throw new FormatException(path);
            View = asset.CloneTree();
            View.pickingMode = PickingMode.Ignore;
            foreach (var sheet in new[] { "variables", "M13/panel" })
            {
                var style = Resources.Load<StyleSheet>(skin.Root + sheet);
                if (!style) style = Resources.Load<StyleSheet>("Skins/dysp/" + sheet);
                if (!style) throw new FormatException(sheet);
                View.styleSheets.Add(style);
            }
            Label Field(string name) => Skin.Require<Label>(View, "data-" + name);
            Button Command(string name) => Skin.Require<Button>(View, "action-" + name);
            switch (page)
            {
                case "pauza":
                    Fields = new[] { Field("aktywny-kurs") };
                    Actions = new[] { Command("wznow"), Command("opcje"), Command("zapisz") };
                    break;
                case "mandat":
                    Fields = new[] { Field("powod"), Field("kwota") };
                    Actions = new[] { Command("obejrzyj-po-zatrzymaniu") };
                    break;
                case "dialog":
                    Fields = new[] { Field("skutek"), Field("wybor") };
                    Actions = new[] { Command("anuluj"), Command("potwierdz") };
                    break;
                case "powiadomienie":
                    Fields = new[] { Field("wynik-operacji") };
                    Actions = new[] { Command("otworz-na-postoju") };
                    break;
                default: throw new ArgumentOutOfRangeException(nameof(page));
            }
        }
    }
}
