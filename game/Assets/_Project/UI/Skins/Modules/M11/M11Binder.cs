using System;
using UnityEngine.UIElements;

namespace Game.UI.Skins.M11
{
    public sealed class M11Binder : IDisposable
    {
        readonly VisualElement host, opener;
        readonly M11Model model;
        readonly Action back;
        VisualElement root;
        Label first, second, outline, reason;
        Button primary, stop, prev, next, cancel;
        string focus;
        Button focused;

        public M11Binder(VisualElement host, M11Model model, Action back, VisualElement opener = null)
        {
            this.host = host;
            this.model = model;
            this.back = back;
            this.opener = opener;
            Build();
            SkinCatalog.Changed += Build;
            model.Changed += Refresh;
        }

        void Build()
        {
            var view = M11Contract.Create(SkinCatalog.Current, model.Page);
            if (root != null) Detach();
            focused = null;
            root = view;
            var names = M11Contract.Names(model.Page);
            primary = root.Q<Button>(names[0]);
            first = root.Q<Label>(names[1]);
            second = root.Q<Label>(names[2]);
            cancel = root.Q<Button>("back");
            primary.clicked += Submit;
            cancel.clicked += Close;
            if (model.Page == "rampa")
            {
                outline = root.Q<Label>(names[3]);
                reason = root.Q<Label>(names[4]);
                stop = root.Q<Button>("action-zatrzymaj");
                stop.clicked += Stop;
            }
            if (model.Page == "czynnosci")
            {
                prev = root.Q<Button>("prev");
                next = root.Q<Button>("next");
                prev.clicked += Previous;
                next.clicked += Next;
            }
            root.RegisterCallback<FocusInEvent>(Remember);
            root.RegisterCallback<NavigationCancelEvent>(Cancel);
            host.Add(root);
            Refresh();
            RestoreFocus();
        }

        void Remember(FocusInEvent e)
        {
            if (e.target is Button button)
            {
                focus = button.name;
                focused = button;
            }
        }

        public void RestoreFocus()
        {
            if (root == null) return;
            var target = focus == null ? null : root.Q<Button>(focus);
            if (target == null || !target.enabledSelf)
                target = primary.enabledSelf ? primary : next?.enabledSelf == true ? next :
                    stop?.enabledSelf == true ? stop : cancel;
            target.Focus();
        }

        void Refresh()
        {
            first.text = model.A ?? "Brak danych";
            second.text = model.B ?? "";
            if (stop != null)
            {
                outline.text = model.C ?? "";
                reason.text = model.D ?? "";
                stop.SetEnabled(model.Stop != null);
            }
            if (prev != null)
            {
                prev.SetEnabled(model.Steps.Length > 1);
                next.SetEnabled(model.Steps.Length > 1);
            }
            primary.SetEnabled(model.Primary != null);
            if (focused != null && !focused.enabledSelf) RestoreFocus();
        }

        void Previous() => model.Move(-1);
        void Next() => model.Move(1);
        void Submit() => model.Primary?.Invoke();
        void Stop() => model.Stop?.Invoke();
        void Cancel(NavigationCancelEvent e)
        {
            e.StopPropagation();
            Close();
        }

        void Close()
        {
            Dispose();
            back?.Invoke();
        }

        public void Dispose()
        {
            if (root == null) return;
            SkinCatalog.Changed -= Build;
            model.Changed -= Refresh;
            Detach();
            root = null;
            opener?.Focus();
        }

        void Detach()
        {
            root.UnregisterCallback<FocusInEvent>(Remember);
            root.UnregisterCallback<NavigationCancelEvent>(Cancel);
            primary.clicked -= Submit;
            cancel.clicked -= Close;
            if (stop != null) stop.clicked -= Stop;
            if (prev != null)
            {
                prev.clicked -= Previous;
                next.clicked -= Next;
            }
            root.RemoveFromHierarchy();
        }
    }
}
