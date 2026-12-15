using System;
using UnityEngine.UIElements;

namespace Game.UI.Skins.M10
{
    public sealed class M10Binder : IDisposable
    {
        readonly VisualElement host, opener;
        readonly M10Model model;
        readonly Action closed;
        VisualElement view;
        Label first, second, status;
        Button run, check, back;

        public M10Binder(VisualElement host, M10Model model, Action closed, VisualElement opener = null)
        {
            this.host = host;
            this.model = model;
            this.closed = closed;
            this.opener = opener;
            Build();
            SkinCatalog.Changed += Build;
            model.Changed += Refresh;
        }

        void Build()
        {
            var focused = host.panel?.focusController.focusedElement as Button;
            string name = focused != null && view?.Contains(focused) == true ? focused.name : null;
            var next = M10Contract.Create(SkinCatalog.Current, model.Page);
            view?.RemoveFromHierarchy();
            view = next;
            var n = M10Contract.Names(model.Page);
            first = view.Q<Label>(n.first);
            second = view.Q<Label>(n.second);
            status = view.Q<Label>("status");
            run = view.Q<Button>(n.run);
            run.clicked += model.Run;
            check = model.Page == "sprzeg" ? view.Q<Button>(n.other) : null;
            if (check != null) check.clicked += model.Check;
            back = view.Q<Button>(model.Page == "przyjecie" ? n.other : "back");
            back.clicked += Close;
            view.RegisterCallback<NavigationCancelEvent>(e => { e.StopPropagation(); Close(); });
            host.Add(view);
            Refresh();
            var target = name == null ? null : view.Q<Button>(name);
            (target?.enabledSelf == true ? target : run.enabledSelf ? run : check?.enabledSelf == true ? check : back).Focus();
        }

        void Refresh()
        {
            first.text = string.IsNullOrWhiteSpace(model.First) ? "—" : model.First;
            second.text = string.IsNullOrWhiteSpace(model.Second) ? "—" : model.Second;
            status.text = model.Available ? model.Notice ?? "" : "Brak danych";
            run.SetEnabled(model.CanRun);
            check?.SetEnabled(model.CanCheck);
        }

        void Close()
        {
            if (view == null) return;
            Dispose();
            closed?.Invoke();
            opener?.Focus();
        }

        public void Dispose()
        {
            SkinCatalog.Changed -= Build;
            model.Changed -= Refresh;
            view?.RemoveFromHierarchy();
            view = null;
        }
    }
}
