using System;
using UnityEngine.UIElements;

namespace Game.UI.Skins.M14
{
    public sealed class M14Binder : IDisposable
    {
        readonly VisualElement host, opener;
        readonly M14Model model;
        readonly Action closed;
        M14Contract ui;
        bool disposed, busy;

        public M14Binder(VisualElement host, M14Model model, Action closed = null, VisualElement opener = null)
        {
            this.host = host;
            this.model = model;
            this.closed = closed;
            this.opener = opener;
            Build();
            SkinCatalog.Changed += Build;
        }

        void Build()
        {
            if (disposed) return;
            var focus = host.panel?.focusController.focusedElement as VisualElement;
            bool restore = ui == null || (focus != null && ui.View.Contains(focus));
            var next = new M14Contract(SkinCatalog.Current, model.Page);
            Detach();
            ui = next;
            ui.First.text = model.First;
            if (ui.Second != null) ui.Second.text = model.Second ?? "—";
            ui.Message.text = model.Message;
            ui.Accept.SetEnabled(!model.Completed && model.Accept != null);
            ui.Accept.clicked += Accept;
            if (ui.Keep != null)
            {
                ui.Keep.SetEnabled(!model.Completed && model.Keep != null);
                ui.Keep.clicked += Keep;
            }
            ui.Back.clicked += Close;
            host.Add(ui.View);
            if (restore)
            {
                var selected = focus is Button && !string.IsNullOrEmpty(focus.name)
                    ? ui.View.Q<Button>(focus.name) : null;
                if (selected == null || !selected.enabledSelf)
                    selected = ui.Accept.enabledSelf ? ui.Accept : ui.Keep?.enabledSelf == true ? ui.Keep : ui.Back;
                selected.Focus();
            }
        }

        void Accept() => Run(model.Accept);
        void Keep() => Run(model.Keep);

        void Run(Func<bool> command)
        {
            if (disposed || busy || command == null || model.Completed) return;
            busy = true;
            try
            {
                model.Execute(command);
                if (model.Completed) Close();
                else ui.Message.text = model.Message;
            }
            finally { busy = false; }
        }

        void Detach()
        {
            if (ui == null) return;
            ui.Accept.clicked -= Accept;
            if (ui.Keep != null) ui.Keep.clicked -= Keep;
            ui.Back.clicked -= Close;
            ui.View.RemoveFromHierarchy();
        }

        void Close()
        {
            if (disposed) return;
            Dispose();
            closed?.Invoke();
            opener?.Focus();
        }

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            SkinCatalog.Changed -= Build;
            Detach();
        }
    }
}
