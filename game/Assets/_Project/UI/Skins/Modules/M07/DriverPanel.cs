using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Game.UI.Skins.M07
{
    public sealed class DriverPanel : IDisposable
    {
        readonly VisualElement host, opener;
        readonly DriverModel model;
        readonly Label[] labels;
        readonly Action back;
        TemplateContainer tree;
        Button first, second;

        public DriverPanel(VisualElement parent, DriverModel data, Action onBack)
        {
            host = parent;
            opener = host.panel?.focusController.focusedElement as VisualElement;
            model = data;
            labels = new Label[data.Values.Length];
            back = onBack;
            Build();
            SkinCatalog.Changed += Build;
        }

        public void Dispose()
        {
            if (tree == null) return;
            SkinCatalog.Changed -= Build;
            var focused = host.panel?.focusController.focusedElement as VisualElement;
            bool restore = focused == null || tree.Contains(focused);
            tree.RemoveFromHierarchy();
            tree = null;
            if (restore) opener?.Focus();
        }

        void Build()
        {
            var focused = host.panel?.focusController.focusedElement as VisualElement;
            bool active = tree != null && focused != null && tree.Contains(focused);
            var skin = SkinCatalog.Current;
            int page = (int)model.Page;
            string path = "M07/" + DriverContract.Paths[page];
            var template = Resources.Load<VisualTreeAsset>(skin.Root + path);
            if (!template) template = Resources.Load<VisualTreeAsset>("Skins/dysp/" + path);
            if (!template) throw new FormatException(path);
            var next = template.CloneTree();
            next.pickingMode = PickingMode.Ignore;
            next.styleSheets.Add(Resources.Load<StyleSheet>(skin.Root + "variables"));
            next.styleSheets.Add(Resources.Load<StyleSheet>(skin.Root + "style"));
            next.styleSheets.Add(Resources.Load<StyleSheet>("Skins/dysp/M07/panel"));
            if (skin.Info.id != "dysp" && Resources.Load<StyleSheet>(skin.Root + "M07/panel") is StyleSheet extra)
                next.styleSheets.Add(extra);
            for (int i = 0; i < labels.Length; i++)
                labels[i] = Skin.Require<Label>(next, "data-" + DriverContract.Fields[page][i]);

            Button Bind(string name, Action run)
            {
                var button = Skin.Require<Button>(next, name);
                button.clicked += () =>
                {
                    if (tree != next || !button.enabledInHierarchy) return;
                    run();
                    Refresh();
                };
                return button;
            }
            first = Bind("action-" + DriverContract.Actions[page][0], () => model.Primary?.Invoke());
            second = Bind("action-" + DriverContract.Actions[page][1], () => model.Secondary?.Invoke());
            bool hud = model.Page == DriverPage.Extended;
            var exit = hud ? null : Bind("back", () => { Dispose(); back?.Invoke(); });
            tree?.RemoveFromHierarchy();
            tree = next;
            host.Add(tree);
            Refresh();
            var target = active ? tree.Q<Button>(focused.name) : null;
            if (target != null && target.enabledSelf) target.Focus();
            else if (!hud) (first.enabledSelf ? first : second.enabledSelf ? second : exit).Focus();
        }

        public void Refresh()
        {
            if (tree == null) return;
            var data = model.Values;
            for (int i = 0; i < labels.Length; i++)
            {
                string value = string.IsNullOrWhiteSpace(data[i]) ? "—" : data[i];
                if (labels[i].text != value) labels[i].text = value;
            }
            bool hud = model.Page == DriverPage.Extended;
            bool hasSource = !string.IsNullOrWhiteSpace(data[0]);
            bool canRun = model.Page == DriverPage.Mail ? !string.IsNullOrWhiteSpace(data[1]) : hasSource;
            bool a = model.Primary != null && (hud || hasSource || model.Page == DriverPage.Radio);
            bool b = model.Secondary != null && (hud || canRun);
            if (first.enabledSelf != a) first.SetEnabled(a);
            if (second.enabledSelf != b) second.SetEnabled(b);
            if (model.Page == DriverPage.Radio) second.text = model.Muted ? "Włącz dźwięk" : "Wycisz";
            if (model.Page == DriverPage.Photos) first.text = model.HudHidden ? "Pokaż HUD" : "Ukryj HUD";
        }
    }
}
