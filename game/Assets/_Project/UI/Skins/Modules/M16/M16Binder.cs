using System;
using UnityEngine.UIElements;

namespace Game.UI.Skins.M16
{
    public sealed class M16Binder : IDisposable
    {
        readonly VisualElement host, opener;
        readonly M16Model model;
        readonly Action close;
        VisualElement root;

        public M16Binder(VisualElement host, M16Model model, Action close = null, VisualElement opener = null)
        {
            this.host = host;
            this.model = model;
            this.close = close;
            this.opener = opener;
            Build();
            SkinCatalog.Changed += Build;
            model.Changed += Build;
        }

        Label Field(string key) => root.Q<Label>("data-" + key);
        Button Bind(string key, Action click, bool enabled)
        {
            var button = root.Q<Button>("action-" + key);
            button.SetEnabled(enabled);
            if (click != null) button.clicked += click;
            return button;
        }

        void Build()
        {
            var focus = host.panel?.focusController.focusedElement as VisualElement;
            bool restore = root == null || (focus != null && root.Contains(focus));
            string name = root != null && focus != null ? focus.name : null;
            var offset = root?.Q<ScrollView>()?.scrollOffset;
            var next = M16Contract.Create(SkinCatalog.Current, model.Page);
            root?.RemoveFromHierarchy();
            root = next;
            root.pickingMode = PickingMode.Ignore;
            root.AddToClassList("m16-overlay");
            var back = root.Q<Button>("back");
            back.clicked += () => { Dispose(); close?.Invoke(); };
            switch (model.Page)
            {
                case "siec":
                    Field("polaczenie").text = model.Status ?? "Sesja niedostępna";
                    Field("uczestnicy").text = model.Detail ?? "Brak uczestników";
                    Bind("dolacz", model.Join, !model.Connected && model.Join != null);
                    Bind("wyjdz", model.Leave, model.Connected && model.Leave != null);
                    break;
                case "wojewodztwa":
                    Field("regiony").text = model.Regions.Count == 0 ? "Brak regionów" : "Regiony na mapie";
                    for (int i = 0; i < model.Regions.Count; i++)
                    {
                        var region = model.Regions[i];
                        Choice(i, region.Label + (region.Available ? "" : "   ·   Niedostępny"));
                    }
                    bool available = model.Regions.Count > 0 && model.Regions[model.Selected].Available;
                    Field("dostep").text = model.Regions.Count == 0 ? "" : available ? "Dostępny" : "Brak dostępu";
                    Bind("wybierz-na-mapie", () => model.Map(model.Regions[model.Selected].Id),
                        available && model.Map != null);
                    break;
                case "cel-przychodu":
                    Target();
                    break;
                case "fracht-powrotny":
                    Freight();
                    break;
            }
            host.Add(root);
            if (offset.HasValue)
            {
                var scroll = root.Q<ScrollView>();
                scroll?.schedule.Execute(() => scroll.scrollOffset = offset.Value);
            }
            if (restore)
            {
                var target = string.IsNullOrEmpty(name) ? null : root.Q(name);
                if (target == null || target.style.display == DisplayStyle.None || !target.focusable || !target.enabledInHierarchy)
                    target = (VisualElement)root.Q<TextField>() ??
                        root.Query<Button>().Where(b => b.enabledInHierarchy).First() ?? back;
                target.Focus();
            }
        }

        void Choice(int index, string label)
        {
            var button = new Button(() => { model.Selected = index; Build(); })
                { name = "choice-" + index, text = label };
            button.AddToClassList("choice");
            button.EnableInClassList("chosen", index == model.Selected);
            root.Q("m16-choices").Add(button);
        }

        void Target()
        {
            Field("cel-pln").text = model.Goal.HasValue ? "Cel   " + M16Model.Money(model.Goal) : "Nie ustalono celu";
            Field("wykonanie").text = "Przychód   " + M16Model.Money(model.Revenue);
            if (model.Goal > 0 && model.Revenue.HasValue)
                Field("wykonanie").text += $"   ·   {(double)model.Revenue.Value / (double)model.Goal.Value:P0}";
            var input = root.Q<TextField>("amount");
            var feedback = root.Q<Label>("feedback");
            input.SetValueWithoutNotify(model.Draft);
            input.SetEnabled(model.Save != null);
            if (model.Save == null) feedback.text = "Zapis celu niedostępny";
            else if (model.Draft.Length > 0 && !model.Amount(out var draft) && draft != model.Goal)
                feedback.text = "Podaj dodatnią kwotę z dokładnością do grosza";
            string action = model.Goal.HasValue ? "zmien" : "ustaw";
            var hidden = root.Q<Button>(model.Goal.HasValue ? "action-ustaw" : "action-zmien");
            hidden.SetEnabled(false);
            hidden.style.display = DisplayStyle.None;
            var save = Bind(action, () =>
            {
                if (!model.Amount(out var amount) || model.Save == null) return;
                if (!model.Save(amount)) { feedback.text = "Nie udało się zapisać celu"; return; }
                model.Goal = amount;
                Build();
            }, model.Save != null && model.Amount(out _));
            input.RegisterValueChangedCallback(evt =>
            {
                model.Draft = evt.newValue;
                bool valid = model.Amount(out var amount);
                feedback.text = valid || amount == model.Goal ? "" : "Podaj dodatnią kwotę z dokładnością do grosza";
                save.SetEnabled(valid && model.Save != null);
            });
        }

        void Freight()
        {
            Field("oddzial").text = "Oddział   " + (model.Status ?? "—");
            Field("zwroty").text = model.Requested ? "Wysłano zgłoszenie" :
                model.Offers.Count == 0 ? "Brak frachtów powrotnych" : "Dostępne frachty";
            for (int i = 0; i < model.Offers.Count; i++)
            {
                var offer = model.Offers[i];
                Choice(i, offer.Label + (model.Comparing ? "   ·   " + M16Model.Money(offer.Margin) : ""));
            }
            Field("marza").text = model.Offers.Count == 0 ? "" :
                "Marża   " + M16Model.Money(model.Offers[model.Selected].Margin);
            Bind("porownaj", () => { model.Comparing = !model.Comparing; Build(); },
                model.Offers.Count > 1).text = model.Comparing ? "Ukryj porównanie" : "Porównaj";
            Bind("przyjmij", () =>
            {
                if (!model.CanRequest) { Build(); return; }
                model.Requested = true;
                var id = model.Offers[model.Selected].Id;
                Build();
                model.Navigation.RequestTrip(id);
            }, model.CanRequest);
        }

        public void Dispose()
        {
            if (root == null) return;
            SkinCatalog.Changed -= Build;
            model.Changed -= Build;
            root.RemoveFromHierarchy();
            root = null;
            opener?.Focus();
        }
    }
}
