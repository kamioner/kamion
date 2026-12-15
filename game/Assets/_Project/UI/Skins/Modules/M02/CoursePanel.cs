using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Game.UI.Skins.M02
{
    public sealed class CoursePanel : IDisposable
    {
        readonly VisualElement host, previous;
        readonly CourseModel model;
        readonly Action back;
        VisualElement tree;
        Button first, second, exit;
        Label notice;

        public CoursePanel(VisualElement host, CourseModel model, Action back)
        {
            this.host = host;
            this.model = model;
            this.back = back;
            previous = host.panel?.focusController.focusedElement as VisualElement;
            Build();
            SkinCatalog.Changed += Build;
        }

        public static VisualElement Create(Skin skin, CourseModel model)
        {
            string path = "M02/" + model.View;
            var asset = Resources.Load<VisualTreeAsset>(skin.Root + path)
                ?? Resources.Load<VisualTreeAsset>("Skins/dysp/" + path);
            if (!asset) throw new FormatException(path);
            var root = asset.CloneTree();
            root.styleSheets.Add(Resources.Load<StyleSheet>(skin.Root + "variables"));
            root.styleSheets.Add(Resources.Load<StyleSheet>(skin.Root + "M02/course")
                ?? Resources.Load<StyleSheet>("Skins/dysp/M02/course"));
            for (int i = 0; i < model.Fields.Length; i++)
            {
                var field = Skin.Require<Label>(root, "data-" + model.Fields[i]);
                field.enableRichText = false;
                field.text = string.IsNullOrWhiteSpace(model.Values[i]) ? "—" : model.Values[i];
            }
            Skin.Require<Label>(root, "status").enableRichText = false;
            Skin.Require<Button>(root, "action-" + model.Primary);
            Skin.Require<Button>(root, "action-" + model.Secondary);
            Skin.Require<Button>(root, "back");
            return root;
        }

        void Build()
        {
            var focused = host.panel?.focusController.focusedElement;
            var next = Create(SkinCatalog.Current, model);
            bool onBack = exit != null && focused == exit;
            bool onSecond = second != null && focused == second;
            tree?.RemoveFromHierarchy();
            tree = next;
            first = tree.Q<Button>("action-" + model.Primary);
            second = tree.Q<Button>("action-" + model.Secondary);
            exit = tree.Q<Button>("back");
            notice = tree.Q<Label>("status");
            first.clicked += () => Press(false);
            second.clicked += () => Press(true);
            exit.clicked += Close;
            host.Add(tree);
            Refresh();
            if (onBack) exit.Focus();
            else if (onSecond && model.SecondaryReady) second.Focus();
            else FocusAction();
        }

        void FocusAction() => (model.Ready ? first : model.SecondaryReady ? second : exit).Focus();

        void Press(bool secondary)
        {
            if (tree == null) return;
            model.Press(secondary);
            if (tree == null) return;
            Refresh();
            FocusAction();
        }

        void Refresh()
        {
            notice.text = model.Notice;
            first.SetEnabled(model.Ready);
            second.SetEnabled(model.SecondaryReady);
        }

        // Host calls this from Update with Time.unscaledDeltaTime, also when paused.
        public void Tick(float elapsed)
        {
            if (tree == null || !model.Tick(elapsed)) return;
            Refresh();
            if (model.Ready) FocusAction();
        }

        void Close()
        {
            Dispose();
            back?.Invoke();
        }

        public void Dispose()
        {
            if (tree == null) return;
            SkinCatalog.Changed -= Build;
            tree.RemoveFromHierarchy();
            tree = null;
            model.Restore();
            previous?.Focus();
        }
    }
}
