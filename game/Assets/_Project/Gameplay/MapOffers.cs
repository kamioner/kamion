using System.Collections.Generic;
using System.Globalization;
using Game.Controls;
using Game.UI;
using Game.UI.Layout;
using Game.UI.Navigation;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Game.Gameplay
{
    /// <summary>Read-only comparison of the available offers in display order. Bind after map.Open().</summary>
    public sealed class MapOffers : MonoBehaviour, IMoveHandler
    {
        static readonly CultureInfo Polish = CultureInfo.GetCultureInfo("pl-PL");
        Canvas mapCanvas;
        Button selector;
        GameObject returnTarget;
        Text heading, payment, result;
        IReadOnlyList<OfferMargin> offers;
        int index;

        public static MapOffers Show(FullMapView map, IReadOnlyList<OfferMargin> available)
        {
            var panel = map.GetComponentInChildren<MapOffers>(true);
            if (!map.GetComponent<Canvas>().enabled || available == null || available.Count == 0)
            {
                if (panel != null) panel.Hide();
                return null;
            }

            if (panel == null)
            {
                var safe = map.transform.Find("SafeArea");
                var rect = Rect(safe, "MapOffers", 20, 306, 480, 172);
                panel = rect.gameObject.AddComponent<MapOffers>();
                panel.mapCanvas = map.GetComponent<Canvas>();
                rect.gameObject.AddComponent<Image>().color = UiPalette.Panel;
                panel.selector = rect.gameObject.AddComponent<Button>();
                panel.selector.navigation = new Navigation { mode = Navigation.Mode.Explicit };
                panel.selector.onClick.AddListener(() => panel.Step(1));
                UiFocus.Decorate(panel.selector, panel.ReturnToMap);
                panel.heading = panel.Row("Offer", 10, UiPalette.Accent);
                panel.payment = panel.Row("Payment", 48, UiPalette.Ink);
                panel.result = panel.Row("Result", 86, UiPalette.Ink);
                panel.Row("Controls", 124, UiPalette.InkMuted, 21).text = "← →  Zmień ofertę     Esc / B  Mapa";
            }

            panel.gameObject.SetActive(true);
            panel.offers = new List<OfferMargin>(available);
            panel.index = 0;
            panel.Render();
            var current = EventSystem.current.currentSelectedGameObject;
            if (current != panel.gameObject)
                panel.returnTarget = current != null && current.transform.IsChildOf(map.transform)
                    ? current : map.transform.Find("SafeArea/Back").gameObject;
            if (panel.returnTarget.TryGetComponent<Button>(out var button) && !button.GetComponent<FocusFrame>())
                UiFocus.Decorate(button);
            panel.selector.Select();
            return panel;
        }

        // FullMapView hides its canvas without disabling its children.
        void LateUpdate()
        {
            if (!mapCanvas.enabled) Hide();
        }

        void Hide()
        {
            if (EventSystem.current != null && EventSystem.current.currentSelectedGameObject == gameObject)
                EventSystem.current.SetSelectedGameObject(mapCanvas.enabled ? returnTarget : null);
            gameObject.SetActive(false);
            offers = null;
        }

        void ReturnToMap() => EventSystem.current.SetSelectedGameObject(returnTarget);

        public void OnMove(AxisEventData e)
        {
            if (e.moveDir == MoveDirection.Right) Step(1);
            else if (e.moveDir == MoveDirection.Left) Step(-1);
            else return;
            e.Use();
        }

        void Step(int delta)
        {
            index = (index + offers.Count + delta) % offers.Count;
            Render();
        }

        void Render()
        {
            var margin = offers[index];
            heading.text = $"Oferta {index + 1} z {offers.Count}";
            payment.text = "Zapłata   " + margin.PaymentPln.ToString("F2", Polish) + " PLN";
            result.text = margin.ResultPln is decimal value
                ? "Przewidywany wynik   " + value.ToString("+0.00;-0.00;0.00", Polish) + " PLN"
                : "Przewidywany wynik   brak danych";
        }

        Text Row(string id, float y, Color color, int size = 25)
        {
            var label = Rect(transform, id, 18, y, 444, 38).gameObject.AddComponent<Text>();
            label.font = UiFonts.Default;
            label.fontSize = size;
            label.color = color;
            label.alignment = TextAnchor.MiddleLeft;
            label.raycastTarget = false;
            return label;
        }

        static RectTransform Rect(Transform parent, string id, float x, float y, float width, float height)
        {
            var rect = (RectTransform)new GameObject(id, typeof(RectTransform)) { layer = parent.gameObject.layer }.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.up;
            rect.anchoredPosition = new Vector2(x, -y);
            rect.sizeDelta = new Vector2(width, height);
            return rect;
        }
    }
}
