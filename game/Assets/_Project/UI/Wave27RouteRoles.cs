using UnityEngine.UIElements;

namespace Game.UI.Skins
{
    public static class Wave27RouteRoles
    {
        // DispatchBoard.Refresh: bind after creating Offers and again after model.Select.
        // Pass the current route supplied to Sync independently of model.Selected.
        public static void Bind(VisualElement offers, Skin skin, string activeId, string selected)
        {
            var map = Skin.Require<Image>(offers, "map");
            var panel = map.parent;
            var active = Line("active-route");
            var preview = Line("offer-preview");
            active.style.color = skin.Ink;
            preview.style.color = skin.Accent;
            active.text = string.IsNullOrWhiteSpace(activeId)
                ? "Brak aktywnego kursu" : "Aktywny kurs · " + activeId;
            bool show = !string.IsNullOrWhiteSpace(selected);
            preview.text = !show ? string.Empty : selected == activeId
                ? "Podgląd oferty · " + selected + " (aktywny kurs)"
                : "Podgląd oferty · " + selected;
            preview.style.display = show ? DisplayStyle.Flex : DisplayStyle.None;

            Label Line(string name)
            {
                var existing = panel.Q<Label>(name);
                if (existing != null) return existing;
                var label = new Label { name = name, enableRichText = false, pickingMode = PickingMode.Ignore };
                panel.Insert(panel.IndexOf(map), label);
                return label;
            }
        }
    }
}
