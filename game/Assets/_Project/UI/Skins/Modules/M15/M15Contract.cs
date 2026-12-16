using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Game.UI.Skins.M15
{
    public sealed class M15Contract
    {
        public readonly VisualElement View;
        public readonly Label Value, Detail, Message;
        public readonly Button Action, Confirm, Back;
        public readonly Image Photo;
        public readonly string Caption;

        public M15Contract(Skin skin, string page, Func<string, VisualTreeAsset> load = null)
        {
            load ??= path => Resources.Load<VisualTreeAsset>(path);
            string file = "M15/" + page;
            var tree = load(skin.Root + file) ?? load("Skins/dysp/" + file);
            if (!tree) throw new FormatException(file);
            View = tree.CloneTree();
            foreach (string name in new[] { "variables", "M15/panel" })
            {
                var sheet = Resources.Load<StyleSheet>(skin.Root + name) ??
                            Resources.Load<StyleSheet>("Skins/dysp/" + name);
                if (!sheet) throw new FormatException(name);
                View.styleSheets.Add(sheet);
            }
            var (first, second, action) = page switch
            {
                "salon" => ("model", "cena", "porownaj"),
                "tuning" => ("czesci", "suma", "przymierz"),
                "umiejetnosci" => ("poziom", "warunki", "wybierz"),
                "osiagniecia" => ("cele", "stan", "filtruj"),
                _ => throw new FormatException(page)
            };
            Value = Skin.Require<Label>(View, "data-" + first);
            Detail = Skin.Require<Label>(View, "data-" + second);
            Message = Skin.Require<Label>(View, "message");
            Action = Skin.Require<Button>(View, "action-" + action);
            Caption = Action.text;
            Back = Skin.Require<Button>(View, "back");
            if (page == "tuning") Confirm = Skin.Require<Button>(View, "action-zatwierdz");
            if (page == "salon") Photo = Skin.Require<Image>(View, "photo");
        }
    }
}
