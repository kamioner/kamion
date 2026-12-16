using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Game.UI.Skins.M09
{
    public sealed class Binder : IDisposable
    {
        readonly VisualElement host;
        readonly Model model;
        readonly Page page;
        readonly Action back;
        readonly int[] pointers = { -1, -1, -1 };
        VisualElement view;
        Label[] labels;
        Label status;
        Button[] buttons;

        public Binder(VisualElement host, Model model, Page page, Action back)
        {
            this.host = host;
            this.model = model;
            this.page = page;
            this.back = back;
            Rebuild();
            SkinCatalog.Changed += Rebuild;
        }

        void Rebuild()
        {
            var next = Contract.Create(SkinCatalog.Current, page);
            Remove();
            view = next;
            status = view.Q<Label>("status");
            labels = Array.ConvertAll(Contract.Labels[(int)page], n => view.Q<Label>(n));
            buttons = Array.ConvertAll(Contract.Buttons[(int)page], n => view.Q<Button>(n));
            var close = view.Q<Button>("back");
            close.clicked += back;
            for (int i = 0; i < buttons.Length; i++)
            {
                int index = i;
                var button = buttons[i];
                button.RegisterCallback<FocusEvent>(_ => model.Focus = button.name);
                if (page == Page.Phone) BindTouch(button, i);
                else button.clicked += () =>
                {
                    if (button.panel == null || !button.enabledInHierarchy) return;
                    model.Focus = button.name;
                    model.Command(page, index)?.Invoke();
                };
            }
            host.Add(view);
            Refresh();
            var target = Array.Find(buttons, b => b.name == model.Focus && b.enabledSelf)
                ?? Array.Find(buttons, b => b.enabledSelf) ?? close;
            target.Focus();
        }

        public void Refresh()
        {
            bool empty = true;
            for (int i = 0; i < labels.Length; i++)
            {
                string value = model.Read(page, i);
                if (!string.IsNullOrEmpty(value)) empty = false;
                else value = "—";
                if (labels[i].text != value) labels[i].text = value;
            }
            if (page == Page.Phone && model.Ready) empty = false;
            string message = empty ? "Brak danych" : "";
            if (status.text != message) status.text = message;
            for (int i = 0; i < buttons.Length; i++)
            {
                bool active = !empty && (page == Page.Phone || model.Command(page, i) != null);
                if (!active && page == Page.Phone) Release(i);
                if (buttons[i].enabledSelf != active) buttons[i].SetEnabled(active);
            }
        }

        void BindTouch(Button button, int i)
        {
            button.clickable = null;
            button.RegisterCallback<PointerDownEvent>(e =>
            {
                if (pointers[i] >= 0 || !model.Ready || e.button != 0) return;
                button.CapturePointer(e.pointerId);
                pointers[i] = e.pointerId;
                button.Focus();
                Apply(button, i, e.position, true);
            });
            button.RegisterCallback<PointerMoveEvent>(e =>
            {
                if (pointers[i] == e.pointerId) Apply(button, i, e.position, false);
            });
            button.RegisterCallback<PointerUpEvent>(e => End(button, i, e.pointerId));
            button.RegisterCallback<PointerCancelEvent>(e => End(button, i, e.pointerId));
            button.RegisterCallback<PointerCaptureOutEvent>(e => End(button, i, e.pointerId));
            button.RegisterCallback<DetachFromPanelEvent>(_ => Release(i));
        }

        void Apply(Button button, int i, Vector2 position, bool down)
        {
            var delta = position - button.worldBound.center;
            delta.y = -delta.y;
            if (i == 0)
            {
                var mm = position * (25.4f / (Screen.dpi > 0 ? Screen.dpi : 160f)); // WORKING_VALUE fallback
                if (down) model.Wheel.PointerDown(delta, mm);
                else model.Wheel.PointerDrag(delta, mm);
                return;
            }
            float raw = Mathf.Clamp01(0.5f + delta.y / button.worldBound.height);
            if (i == 1) model.Pedals.ThrottleRaw = raw;
            else model.Pedals.BrakeRaw = raw;
        }

        void End(Button button, int i, int pointer)
        {
            if (pointers[i] != pointer) return;
            Release(i);
            if (button.HasPointerCapture(pointer)) button.ReleasePointer(pointer);
        }

        void Release(int i)
        {
            if (pointers[i] < 0) return;
            pointers[i] = -1;
            if (i == 0) model.Wheel.PointerUp();
            else if (i == 1) model.Pedals.ThrottleRaw = 0;
            else model.Pedals.BrakeRaw = 0;
        }

        void Remove()
        {
            if (page == Page.Phone)
                for (int i = 0; i < pointers.Length; i++) Release(i);
            view?.RemoveFromHierarchy();
        }

        public void Dispose()
        {
            SkinCatalog.Changed -= Rebuild;
            Remove();
        }
    }
}
