using System;
using UnityEngine.UIElements;

namespace Game.UI.Skins.M15
{
    // Owns the snapshot (including its optional camera texture) until close.
    public sealed class M15Binder : IDisposable
    {
        readonly VisualElement host, opener;
        readonly M15Model model;
        readonly Action closed;
        M15Contract ui;
        bool moving, disposed;

        public M15Binder(VisualElement host, M15Model model, VisualElement opener = null,
            Action closed = null, bool moving = false)
        {
            this.host = host;
            this.model = model;
            this.opener = opener;
            this.closed = closed;
            this.moving = moving;
            Build();
            SkinCatalog.Changed += Build;
        }

        void Build()
        {
            var focus = host.panel?.focusController.focusedElement as VisualElement;
            bool restore = ui == null || (focus != null && ui.View.Contains(focus));
            var next = new M15Contract(SkinCatalog.Current, model.Page);
            if (ui != null)
            {
                next.View.Q<ScrollView>().scrollOffset = ui.View.Q<ScrollView>().scrollOffset;
                Detach();
            }
            ui = next;
            ui.View.pickingMode = PickingMode.Ignore;
            ui.Action.clicked += Act;
            if (ui.Confirm != null) ui.Confirm.clicked += Confirm;
            ui.Back.clicked += Back;
            if (ui.Photo != null)
            {
                ui.Photo.image = model.Photo;
                ui.Photo.style.display = model.Photo ? DisplayStyle.Flex : DisplayStyle.None;
            }
            host.Add(ui.View);
            Refresh();
            if (restore)
            {
                var target = focus == null ? null : ui.View.Q<Button>(focus.name);
                if (target == null || !target.enabledSelf) target = ui.Action.enabledSelf ? ui.Action : ui.Back;
                target.Focus();
            }
        }

        void Refresh()
        {
            ui.Value.text = model.Value ?? "Brak danych";
            ui.Detail.text = model.Detail ?? "—";
            ui.Message.text = moving && ui.Confirm != null ? "Zatrzymaj pojazd" : model.Message;
            ui.Action.SetEnabled(model.CanAct && (!moving || ui.Confirm == null));
            ui.Confirm?.SetEnabled(model.CanConfirm && !moving);
            ui.Action.text = !model.Active ? ui.Caption : model.Page switch
            {
                "salon" => "Ukryj porównanie",
                "tuning" => "Cofnij przymiarkę",
                "osiagniecia" => "Wszystkie cele",
                _ => ui.Caption
            };
        }

        public void SampleMotion(bool isMoving)
        {
            if (disposed || moving == isMoving || ui.Confirm == null) return;
            moving = isMoving;
            if (moving && model.Active) model.Act();
            Refresh();
        }

        void Act()
        {
            if (!ui.Action.enabledSelf) return;
            model.Act();
            if (disposed) return;
            Refresh();
            if (!ui.Action.enabledSelf) ui.Back.Focus();
        }

        void Confirm()
        {
            if (!ui.Confirm.enabledSelf) return;
            model.Confirm();
            if (disposed) return;
            Refresh();
            if (!ui.Confirm.enabledSelf) ui.Back.Focus();
        }

        void Back()
        {
            Dispose();
            closed?.Invoke();
        }

        void Detach()
        {
            ui.Action.clicked -= Act;
            if (ui.Confirm != null) ui.Confirm.clicked -= Confirm;
            ui.Back.clicked -= Back;
            ui.View.RemoveFromHierarchy();
        }

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            SkinCatalog.Changed -= Build;
            Detach();
            model.Dispose();
            opener?.Focus();
        }
    }
}
