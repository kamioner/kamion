using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Game.UI.Skins
{
    /// <summary>The payout screen and, after "Biorę", one line that leads to the pickup.</summary>
    public sealed class PayoutView : IDisposable
    {
        readonly UIDocument document;
        readonly PanelSettings panel;
        readonly Action take, stop, cancel, takeFromMemory;
        PayoutCard card;
        string hint;
        bool retry;
        Label hintLabel;

        public VisualElement Root => document.rootVisualElement;
        public bool Visible => card != null || hint != null;

        public PayoutView(Action take, Action stop, Action cancel, Action takeFromMemory = null)
        {
            this.take = take;
            this.takeFromMemory = takeFromMemory;
            this.stop = stop;
            this.cancel = cancel;
            panel = ScriptableObject.CreateInstance<PanelSettings>();
            panel.themeStyleSheet = Resources.Load<ThemeStyleSheet>("Skins/Runtime");
            panel.scaleMode = PanelScaleMode.ScaleWithScreenSize;
            panel.referenceResolution = new Vector2Int(1920, 1080);
            panel.screenMatchMode = PanelScreenMatchMode.Expand;
            // Above the driving HUD, below the map and the dispatch board (950, 951).
            panel.sortingOrder = 949;
            var host = new GameObject("Wypłata");
            host.SetActive(false);
            document = host.AddComponent<UIDocument>();
            document.panelSettings = panel;
            host.SetActive(true);
            Root.pickingMode = PickingMode.Ignore;
            SkinCatalog.Changed += Draw;
        }

        public void ShowCard(PayoutCard data)
        {
            card = data;
            hint = null;
            Draw();
        }

        // The driving confirm key can arrive before UI Toolkit submits the focused button.
        public void ConfirmFocused()
        {
            if (card == null) return;
            var focused = Root.focusController?.focusedElement as Button;
            if (!card.HasNext || focused?.name == "stop") stop();
            else if (focused?.name == "memory" && card.NextBonus > 0 && takeFromMemory != null) takeFromMemory();
            else take();
        }

        /// <param name="again">Adds the button that repeats a refused request.</param>
        public void ShowHint(string text, bool again)
        {
            if (card == null && hint != null && retry == again)
            {
                if (hint != text) hintLabel.text = hint = text;
                return;
            }
            card = null;
            hint = text;
            retry = again;
            Draw();
        }

        public void Hide()
        {
            if (!Visible) return;
            card = null;
            hint = null;
            hintLabel = null;
            // Scene unload may disable the document before CourseFinale.OnDisable.
            if (document) document.rootVisualElement?.Clear();
        }

        void Draw()
        {
            Root.Clear();
            hintLabel = null;
            if (card != null) DrawCard();
            else if (hint != null) DrawHint();
        }

        void DrawCard()
        {
            var skin = SkinCatalog.Current;
            float size = skin.Data.size, gap = skin.Data.gap;
            Root.style.alignItems = Align.Center;
            Root.style.justifyContent = Justify.Center;
            var sheet = Box(skin, 940);
            sheet.name = "payout";
            // Keep the dashboard digits out of the fuel and distance columns.
            var paper = skin.Panel;
            paper.a = 1f;
            sheet.style.backgroundColor = paper;
            // Leave room for the parking brake below a wrapped payout at 1280 × 720.
            sheet.style.marginBottom = 4 * gap;
            Root.Add(sheet);

            sheet.Add(Text("heading", card.Heading + "  ·  " + card.AmountLabel, size, skin.Muted));
            var result = new VisualElement { name = "result" };
            result.style.flexDirection = FlexDirection.Row;
            result.style.alignItems = Align.Center;
            result.style.justifyContent = Justify.SpaceBetween;
            var amount = Text(card.Profit.HasValue ? "profit" : "amount", card.Amount, size * 3, skin.Accent);
            amount.style.unityFontStyleAndWeight = FontStyle.Bold;
            result.Add(amount);
            if (card.FuelCost.HasValue)
            {
                var breakdown = Text("breakdown", card.Breakdown, size, skin.Ink);
                breakdown.style.marginLeft = gap;
                breakdown.style.flexShrink = 1;
                result.Add(breakdown);
            }
            sheet.Add(result);
            float detail = size * 0.84f;

            var lines = new VisualElement { name = "lines" };
            lines.style.marginTop = gap;
            foreach (var (name, value) in card.Lines)
            {
                var row = new VisualElement();
                row.style.flexDirection = FlexDirection.Row;
                row.style.justifyContent = Justify.SpaceBetween;
                row.Add(Text(null, name, detail, skin.Muted));
                row.Add(Text(null, value, detail, skin.Ink));
                lines.Add(row);
            }


            var company = new VisualElement();
            company.style.flexDirection = FlexDirection.Row;
            company.style.justifyContent = Justify.SpaceBetween;
            company.style.marginTop = gap;
            company.style.paddingTop = gap;
            company.style.borderTopWidth = 1;
            company.style.borderTopColor = skin.Button;
            var balance = Text("company", card.CompanyLine, size, skin.Ink);
            balance.style.flexShrink = 1;
            balance.style.marginRight = gap;
            company.Add(balance);
            company.Add(Text("saved", card.SaveLine, size, card.Saved ? skin.Muted : skin.Accent));
            sheet.Add(company);
            if (!string.IsNullOrWhiteSpace(card.Freight))
                sheet.Add(Text("freight", "Dostarczono " + card.Freight, detail, skin.Ink));
            if (card.DockLine != null)
                sheet.Add(Text("dock", "Cofanie  ·  " + card.DockLine, detail, skin.Ink));

            var buttons = new VisualElement();
            buttons.style.flexDirection = FlexDirection.Row;
            buttons.style.marginTop = gap;
            Button first;
            if (card.HasNext)
            {
                var next = new VisualElement { name = "next" };
                next.style.backgroundColor = skin.Row;
                next.style.marginTop = gap;
                next.style.paddingTop = next.style.paddingBottom = gap;
                next.style.paddingLeft = next.style.paddingRight = gap;
                next.Add(Text(null, "Następny kurs", size, skin.Muted));
                var title = Text("next-title", card.NextLine, size * 1.25f, skin.Ink);
                title.style.unityFontStyleAndWeight = FontStyle.Bold;
                next.Add(title);
                next.Add(Text("next-note", card.NextNote, detail, skin.Muted));
                sheet.Add(next);
                bool memory = card.NextBonus > 0 && takeFromMemory != null;
                buttons.Add(first = Action("take", memory ? "Z GPS" : "Biorę", take, true));
                if (memory) buttons.Add(Action("memory", ReceiptMoney.MemoryOffer(card.NextBonus.Value), takeFromMemory, false));
                buttons.Add(Action("stop", card.JustPaid ? "Wystarczy na dziś" : "Zamknij", stop, false));
            }
            else buttons.Add(first = Action("stop", "Zamknij", stop, true));
            sheet.Add(buttons);
            if (!string.IsNullOrWhiteSpace(card.Course))
            {
                var course = Text("course", card.Course, detail, skin.Muted);
                course.style.marginTop = gap;
                sheet.Add(course);
            }
            sheet.Add(lines);
            string goal = card.Goal;
            if (goal.Length > 0) sheet.Add(Text("goal", goal, detail, skin.Muted));
            first.Focus();
        }

        void DrawHint()
        {
            var skin = SkinCatalog.Current;
            Root.style.alignItems = Align.Center;
            Root.style.justifyContent = Justify.FlexStart;
            var line = Box(skin, 0);
            line.name = "pickup";
            // The same height on the screen as the dock messages (DeliveryReceiptView).
            line.style.marginTop = Length.Percent(12);
            line.style.flexDirection = FlexDirection.Row;
            line.style.alignItems = Align.Center;
            Root.Add(line);
            line.Add(hintLabel = Text("hint", hint, skin.Data.size, skin.Ink));
            if (retry) line.Add(Action("again", "Spróbuj ponownie", take, true));
            // Not focused: Enter must not cancel the course while driving.
            line.Add(Action("cancel", "Rezygnuję", cancel, false));
        }

        static VisualElement Box(Skin skin, float width)
        {
            var box = new VisualElement();
            if (width > 0) box.style.width = width;
            box.style.backgroundColor = skin.Panel;
            box.style.paddingTop = box.style.paddingBottom = skin.Data.gap * 2;
            box.style.paddingLeft = box.style.paddingRight = skin.Data.gap * 2;
            box.style.borderTopLeftRadius = box.style.borderTopRightRadius =
                box.style.borderBottomLeftRadius = box.style.borderBottomRightRadius = skin.Data.radius;
            return box;
        }

        static Label Text(string name, string text, float size, Color color)
        {
            var label = new Label(text) { name = name, pickingMode = PickingMode.Ignore };
            label.style.fontSize = size;
            label.style.color = color;
            label.style.whiteSpace = WhiteSpace.Normal;
            return label;
        }

        static Button Action(string name, string text, Action run, bool main)
        {
            var skin = SkinCatalog.Current;
            var button = new Button(run) { name = name, text = text };
            var idle = main ? skin.Accent : skin.Button;
            button.style.backgroundColor = idle;
            button.style.color = main ? skin.OnAccent : skin.Ink;
            button.style.fontSize = skin.Data.size;
            button.style.paddingTop = button.style.paddingBottom = skin.Data.gap;
            button.style.paddingLeft = button.style.paddingRight = skin.Data.gap * 2;
            button.style.marginLeft = 0;
            button.style.marginRight = skin.Data.gap;
            void Edge(Color color)
            {
                button.style.borderTopWidth = button.style.borderBottomWidth =
                    button.style.borderLeftWidth = button.style.borderRightWidth = 3;
                button.style.borderTopColor = button.style.borderBottomColor =
                    button.style.borderLeftColor = button.style.borderRightColor = color;
            }
            Edge(idle);
            button.RegisterCallback<FocusInEvent>(_ => Edge(skin.Ink));
            button.RegisterCallback<FocusOutEvent>(_ => Edge(idle));
            return button;
        }

        public void Dispose()
        {
            SkinCatalog.Changed -= Draw;
            if (document) UnityEngine.Object.Destroy(document.gameObject);
            UnityEngine.Object.Destroy(panel);
        }
    }
}
