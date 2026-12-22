using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Game.UI.Skins
{
    public sealed class DeliveryReceiptView : IDisposable
    {
        readonly UIDocument document;
        readonly PanelSettings panel;
        readonly Button action, close;
        readonly Label receipt;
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
            action = new Button(() => { if (action.enabledSelf) confirm(); }) { name = "unload" };
            action.style.marginTop = Length.Percent(12);
            root.Add(action);
            receipt = new Label { name = "receipt" };
            receipt.style.marginTop = Length.Percent(12);
            root.Add(receipt);
            close = new Button(Hide) { name = "close-receipt", text = "Zamknij" };
            root.Add(close);
            Hide();
            SkinCatalog.Changed += Style;
            Style();
        }

        void Style()
        {
            var skin = SkinCatalog.Current;
            receipt.style.backgroundColor = skin.Panel;
            receipt.style.color = skin.Ink;
            receipt.style.fontSize = skin.Data.size;
            receipt.style.paddingTop = receipt.style.paddingBottom = skin.Data.gap;
            receipt.style.paddingLeft = receipt.style.paddingRight = skin.Data.gap;
            close.style.backgroundColor = skin.Accent;
            close.style.color = skin.OnAccent;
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
            action.style.display = receipt.style.display = close.style.display = DisplayStyle.None;
        }

        public void ShowReason(string reason)
        {
            Hide();
            receipt.text = reason;
            receipt.style.display = DisplayStyle.Flex;
        }

        public void ShowReady()
        {
            Hide();
            action.SetEnabled(true);
            action.text = Game.UI.Navigation.NavText.ConfirmUnload;
            action.style.display = DisplayStyle.Flex;
        }

        public void ShowPaid(Guid id, decimal payment, decimal balance, string course = null)
        {
            Hide();
            receipt.tooltip = id.ToString("N");
            receipt.text = ReceiptMoney.Line(id, payment, balance, course);
            receipt.style.display = close.style.display = DisplayStyle.Flex;
        }

        public void Dispose()
        {
            SkinCatalog.Changed -= Style;
            if (document) UnityEngine.Object.Destroy(document.gameObject);
            UnityEngine.Object.Destroy(panel);
        }
    }
}
