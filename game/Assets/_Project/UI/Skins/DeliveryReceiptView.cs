using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Game.UI.Skins
{
    public sealed class DeliveryReceiptView : IDisposable
    {
        readonly UIDocument document;
        readonly PanelSettings panel;
        readonly Button action, next, close;
        Action nextJob;
        /// <summary>The receipt of a paid delivery is on the screen.</summary>
        public bool Paid { get; private set; }
        readonly Label receipt, guide;
        public VisualElement Root => document.rootVisualElement;

        public DeliveryReceiptView(Action confirm)
        {
            panel = ScriptableObject.CreateInstance<PanelSettings>();
            panel.themeStyleSheet = Resources.Load<ThemeStyleSheet>("Skins/Runtime");
            panel.scaleMode = PanelScaleMode.ScaleWithScreenSize;
            panel.referenceResolution = new Vector2Int(1920, 1080);
            panel.screenMatchMode = PanelScreenMatchMode.Expand;
            panel.sortingOrder = 950;
            var host = new GameObject("Rozładunek");
            host.SetActive(false);
            document = host.AddComponent<UIDocument>();
            document.panelSettings = panel;
            host.SetActive(true);
            var root = document.rootVisualElement;
            root.pickingMode = PickingMode.Ignore;
            root.style.alignItems = Align.Center;
            guide = new Label { name = "guide", pickingMode = PickingMode.Ignore };
            guide.style.display = DisplayStyle.None;
            guide.style.marginTop = Length.Percent(12);
            root.Add(guide);
            action = new Button(() => { if (action.enabledSelf) confirm(); }) { name = "unload" };
            action.style.marginTop = Length.Percent(12);
            root.Add(action);
            receipt = new Label { name = "receipt" };
            receipt.style.marginTop = Length.Percent(12);
            root.Add(receipt);
            next = new Button(() => nextJob?.Invoke()) { name = "next-job" };
            root.Add(next);
            close = new Button(Hide) { name = "close-receipt", text = "Zamknij" };
            root.Add(close);
            Hide();
            SkinCatalog.Changed += Style;
            Style();
        }

        void Style()
        {
            var skin = SkinCatalog.Current;
            foreach (var label in new[] { receipt, guide })
            {
                label.style.backgroundColor = skin.Panel;
                label.style.color = skin.Ink;
                label.style.fontSize = skin.Data.size;
                label.style.paddingTop = label.style.paddingBottom = skin.Data.gap;
                label.style.paddingLeft = label.style.paddingRight = skin.Data.gap;
            }
            Place();
            close.style.backgroundColor = skin.Button;
            close.style.color = skin.Ink;
            next.style.backgroundColor = skin.Accent;
            next.style.color = skin.OnAccent;
            next.style.fontSize = skin.Data.size;
            next.style.paddingTop = next.style.paddingBottom = skin.Data.gap;
            next.style.paddingLeft = next.style.paddingRight = skin.Data.gap * 2;
            close.style.fontSize = skin.Data.size;
            action.style.backgroundColor = skin.Accent;
            action.style.color = skin.OnAccent;
            action.style.fontSize = skin.Data.size;
            action.style.paddingTop = action.style.paddingBottom = skin.Data.gap;
            action.style.paddingLeft = action.style.paddingRight = skin.Data.gap * 2;
        }

        public void Hide()
        {
            action.SetEnabled(false);
            Paid = false;
            next.style.display = action.style.display = receipt.style.display = close.style.display = DisplayStyle.None;
        }

        /// <summary>One line above the button or the receipt (first course). Null hides it. Survives <see cref="Hide"/>.</summary>
        public void SetGuide(string text)
        {
            guide.text = text ?? "";
            guide.style.display = string.IsNullOrEmpty(text) ? DisplayStyle.None : DisplayStyle.Flex;
            Place();
        }

        // The first visible line keeps the usual height on the screen, the next one follows it closely.
        void Place()
        {
            var top = string.IsNullOrEmpty(guide.text) ? Length.Percent(12) : new Length(SkinCatalog.Current.Data.gap);
            action.style.marginTop = receipt.style.marginTop = top;
        }

        public void ShowReason(string reason)
        {
            Hide();
            receipt.text = reason;
            receipt.style.display = DisplayStyle.Flex;
        }

        public void ShowReady(string key = null)
        {
            Hide();
            action.SetEnabled(true);
            action.text = WithKey(Game.UI.Navigation.NavText.ConfirmUnload, key);
            action.style.display = DisplayStyle.Flex;
        }

        public void ShowPaid(Guid id, decimal payment, decimal balance, string course = null,
            Action onNext = null, string key = null)
        {
            Hide();
            receipt.tooltip = id.ToString("N");
            receipt.text = ReceiptMoney.Line(id, payment, balance, course);
            receipt.style.display = close.style.display = DisplayStyle.Flex;
            Paid = true;
            nextJob = onNext;
            if (onNext == null) return;
            next.text = WithKey("Następne zlecenie", key);
            next.style.display = DisplayStyle.Flex;
        }

        static string WithKey(string text, string key) => string.IsNullOrEmpty(key) ? text : text + "   [" + key + "]";

        public void Dispose()
        {
            SkinCatalog.Changed -= Style;
            if (document) UnityEngine.Object.Destroy(document.gameObject);
            UnityEngine.Object.Destroy(panel);
        }
    }
}
