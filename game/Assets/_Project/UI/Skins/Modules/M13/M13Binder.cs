using System;
using UnityEngine.UIElements;

namespace Game.UI.Skins.M13
{
    public sealed class M13Binder : IDisposable
    {
        readonly VisualElement host, opener;
        readonly M13Model model;
        M13Contract current;
        int last;
        bool disposed;

        public M13Binder(VisualElement host, M13Model model, VisualElement opener = null)
        {
            this.host = host;
            this.model = model;
            this.opener = opener;
            Build();
            SkinCatalog.Changed += Build;
        }

        void Build()
        {
            var focused = host.panel?.focusController.focusedElement as Button;
            int index = current == null ? -1 : Array.IndexOf(current.Actions, focused);
            bool restore = current == null ? !model.Passive : index >= 0;
            if (index >= 0) last = index;
            var next = new M13Contract(SkinCatalog.Current, model.Page);
            for (int i = 0; i < next.Fields.Length; i++)
                next.Fields[i].text = model.Values[i];
            for (int i = 0; i < next.Actions.Length; i++)
            {
                int command = i;
                next.Actions[i].clicked += () => Run(next, command);
            }
            if (!model.Passive)
                next.View.RegisterCallback<NavigationCancelEvent>(evt =>
                {
                    evt.StopPropagation();
                    Run(next, 0);
                });
            current?.View.RemoveFromHierarchy();
            current = next;
            host.Add(next.View);
            Refresh();
            if (restore) ReturnFocus();
        }

        // Host calls this while visible. No formatting or tree queries during driving.
        public void Refresh()
        {
            if (disposed) return;
            for (int i = 0; i < current.Actions.Length; i++)
            {
                var button = current.Actions[i];
                bool enabled = model.CanRun(i);
                if (button.enabledSelf != enabled) button.SetEnabled(enabled);
            }
        }

        public void ReturnFocus()
        {
            if (disposed) return;
            if (current.Actions[last].enabledSelf) current.Actions[last].Focus();
            else foreach (var button in current.Actions)
                if (button.enabledSelf) { button.Focus(); break; }
        }

        void Run(M13Contract source, int index)
        {
            if (disposed || source != current || !model.CanRun(index)) return;
            last = index;
            if (model.Page != "pauza" || index == 0) Dispose();
            model.Commands[index]();
        }

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            SkinCatalog.Changed -= Build;
            current.View.RemoveFromHierarchy();
            if (!model.Passive) opener?.Focus();
        }
    }
}
