using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Game.UI.Skins
{
    public sealed class DeliveryReceiptView : IDisposable
    {
        readonly UIDocument document;
        readonly PanelSettings panel;
        readonly Button action;
        bool paid;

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
            action = new Button(() => { if (paid) Hide(); else confirm(); }) { name = "unload" };
            action.style.marginTop = Length.Percent(12);
            root.Add(action);
            Hide();
            SkinCatalog.Changed += Style;
            Style();
        }

        void Style()
        {
            var skin = SkinCatalog.Current;
            action.style.backgroundColor = skin.Accent;
            action.style.color = skin.OnAccent;
            action.style.fontSize = skin.Data.size;
            action.style.paddingTop = action.style.paddingBottom = skin.Data.gap;
            action.style.paddingLeft = action.style.paddingRight = skin.Data.gap * 2;
        }

        public void Hide() => action.style.display = DisplayStyle.None;

        public void ShowReady()
        {
            paid = false;
            action.text = "Potwierdź rozładunek";
            action.style.display = DisplayStyle.Flex;
        }

        public void ShowPaid(Guid id, decimal payment, decimal balance)
        {
            paid = true;
            action.text = $"Pokwitowanie {id:N}\nWypłacono {payment:N2} PLN    Saldo {balance:N2} PLN\nZamknij";
            action.style.display = DisplayStyle.Flex;
        }

        public void Dispose()
        {
            SkinCatalog.Changed -= Style;
            if (document) UnityEngine.Object.Destroy(document.gameObject);
            UnityEngine.Object.Destroy(panel);
        }
    }
}
