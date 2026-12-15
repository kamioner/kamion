using System;
using UnityEngine.UIElements;

namespace Game.UI.Skins.M12
{
    public sealed class M12Binder : IDisposable
    {
        readonly VisualElement host, opener;
        readonly M12Model model;
        readonly Action close, history;
        VisualElement root;
        Button primary, archive;
        Label first, second, result;
        bool disposed;

        public M12Binder(VisualElement host, M12Model model, Action close = null,
            Action history = null, VisualElement opener = null)
        {
            this.host = host;
            this.model = model;
            this.close = close;
            this.history = history;
            this.opener = opener;
            Build();
            SkinCatalog.Changed += Build;
            model.Changed += Refresh;
        }

        void Build()
        {
            var focused = host.panel?.focusController.focusedElement as VisualElement;
            bool initial = root == null;
            bool restore = initial || (focused != null && root.Contains(focused));
            bool onHistory = focused != null && focused == archive;
            var next = M12Contract.Create(SkinCatalog.Current, model.Page);
            root?.RemoveFromHierarchy();
            root = next;
            root.pickingMode = PickingMode.Ignore;
            switch (model.Page)
            {
                case "kwit":
                    first = root.Q<Label>("data-pln");
                    second = root.Q<Label>("data-koszt");
                    result = root.Q<Label>("data-wynik");
                    primary = root.Q<Button>("action-zamknij");
                    archive = root.Q<Button>("action-historia");
                    archive.SetEnabled(history != null);
                    archive.clicked += OpenHistory;
                    break;
                case "ocena-klienta":
                    first = root.Q<Label>("data-uwagi");
                    second = root.Q<Label>("data-liczba-wyplat");
                    primary = root.Q<Button>("action-dalej");
                    break;
                case "ladowanie":
                    first = root.Q<Label>("data-region");
                    second = root.Q<Label>("data-etap");
                    primary = root.Q<Button>("action-wroc-przy-bledzie");
                    break;
                case "streaming":
                    first = root.Q<Label>("data-gotowosc-portalu");
                    root.Q<Button>().SetEnabled(false);
                    break;
            }
            if (primary != null)
            {
                primary.SetEnabled(close != null);
                primary.clicked += Finish;
            }
            Refresh();
            host.Add(root);
            if (restore && (model.Page != "ladowanie" || model.Failed))
                (onHistory ? archive : primary)?.Focus();
        }

        void Refresh()
        {
            if (model.Page == "streaming")
                root.style.display = model.Blocked ? DisplayStyle.Flex : DisplayStyle.None;
            first.text = model.First ?? "";
            if (second != null) second.text = model.Second;
            if (result != null) result.text = model.Result;
            if (model.Page == "ladowanie")
            {
                primary.style.display = model.Failed ? DisplayStyle.Flex : DisplayStyle.None;
                if (model.Failed && root.parent != null) primary.Focus();
            }
        }

        void OpenHistory()
        {
            if (!disposed) history?.Invoke();
        }

        public void ReturnFromHistory()
        {
            if (!disposed) archive?.Focus();
        }

        void Finish()
        {
            if (disposed || close == null || (model.Page == "ladowanie" && !model.Failed)) return;
            Dispose();
            close();
        }

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            SkinCatalog.Changed -= Build;
            model.Changed -= Refresh;
            root.RemoveFromHierarchy();
            opener?.Focus();
        }
    }
}
