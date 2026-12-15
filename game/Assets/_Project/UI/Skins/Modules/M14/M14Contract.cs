using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Game.UI.Skins.M14
{
    public sealed class M14Contract
    {
        public readonly VisualElement View;
        public readonly Label First, Second, Message;
        public readonly Button Accept, Keep, Back;

        public M14Contract(Skin skin, string page, Func<string, VisualTreeAsset> load = null)
        {
            load ??= path => Resources.Load<VisualTreeAsset>(path);
            string file = "M14/" + page;
            var asset = load(skin.Root + file);
            if (!asset) asset = load("Skins/dysp/" + file);
            if (!asset) throw new FormatException(file);
            View = asset.CloneTree();
            foreach (string sheet in new[] { "variables", "style", "M14/panel" })
            {
                var style = Resources.Load<StyleSheet>(skin.Root + sheet);
                if (!style) throw new FormatException(sheet);
                View.styleSheets.Add(style);
            }
            Message = Skin.Require<Label>(View, "message");
            Back = Skin.Require<Button>(View, "back");
            switch (page)
            {
                case "blad-zapisu":
                    First = Skin.Require<Label>(View, "data-zawieszony-zapis");
                    Second = Skin.Require<Label>(View, "data-wersja");
                    Accept = Skin.Require<Button>(View, "action-ponow");
                    Keep = Skin.Require<Button>(View, "action-zachowaj-poprzedni");
                    break;
                case "odzyskanie-planu":
                    First = Skin.Require<Label>(View, "data-ostatnia-pelna-lista");
                    Accept = Skin.Require<Button>(View, "action-przywroc");
                    break;
                case "kadra":
                    First = Skin.Require<Label>(View, "data-kandydat");
                    Second = Skin.Require<Label>(View, "data-stawka");
                    Accept = Skin.Require<Button>(View, "action-zatrudnij");
                    break;
                case "garaze":
                    First = Skin.Require<Label>(View, "data-lokalizacja");
                    Second = Skin.Require<Label>(View, "data-miejsca");
                    Accept = Skin.Require<Button>(View, "action-kup");
                    break;
                default: throw new ArgumentOutOfRangeException(nameof(page));
            }
        }
    }
}
