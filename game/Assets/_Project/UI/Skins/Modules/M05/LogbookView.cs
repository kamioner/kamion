using System;
using System.Globalization;
using System.Linq;
using Game.Core.Navigation;
using UnityEngine;
using UnityEngine.UIElements;

namespace Game.UI.Skins.M05
{
    public sealed class LogbookView : IDisposable
    {
        static readonly string[] Paths = { "mapa", "finanse", "raport-dnia", "historia" };
        static readonly CultureInfo Polish = CultureInfo.GetCultureInfo("pl-PL");
        static string Money(decimal? value) => value?.ToString("N2", Polish) + (value.HasValue ? " PLN" : "Brak danych");

        readonly VisualElement host;
        readonly Logbook data;
        readonly Page page;
        VisualElement root;
        public LogbookView(VisualElement host, Logbook data, Page page)
        {
            this.host = host;
            this.data = data;
            this.page = page;
            Refresh();
            SkinCatalog.Changed += Refresh;
        }

        public void Dispose()
        {
            SkinCatalog.Changed -= Refresh;
            root?.RemoveFromHierarchy();
            root = null;
        }

        T Find<T>(string name) where T : VisualElement => Skin.Require<T>(root, name);
        void Field(string key, string value) => Find<Label>("data-" + key).text = value;
        void Bind(string name, Action action)
        {
            var button = Find<Button>(name);
            button.SetEnabled(action != null);
            if (action != null) button.clicked += action;
        }

        public void Refresh()
        {
            var skin = SkinCatalog.Current;
            string file = "M05/" + Paths[(int)page];
            var template = Resources.Load<VisualTreeAsset>(skin.Root + file) ??
                Resources.Load<VisualTreeAsset>("Skins/dysp/" + file);
            if (!template) throw new FormatException(file);
            root?.RemoveFromHierarchy();
            root = template.CloneTree();
            root.style.flexGrow = 1;
            root.styleSheets.Add(Resources.Load<StyleSheet>(skin.Root + "variables"));
            root.styleSheets.Add(Resources.Load<StyleSheet>("Skins/dysp/M05/layout"));
            var extra = Resources.Load<StyleSheet>(skin.Root + "M05/variant");
            if (extra) root.styleSheets.Add(extra);
            Bind("back", data.Back ?? Dispose);
            switch (page)
            {
                case Page.Map: Map(); break;
                case Page.Finance: Finance(); break;
                case Page.Day:
                    bool ready = data.Closing.HasValue && data.SimulationDay.HasValue;
                    Field("saldo-o-00-00", ready ? $"Dzień {data.SimulationDay}   /   {Money(data.Closing)}" : "Brak zamkniętej doby");
                    Bind("action-otworz-szczegoly", ready && data.Details != null ?
                        () => data.Details(data.SimulationDay.Value) : (Action)null);
                    break;
                case Page.History: History(); break;
            }
            root.RegisterCallback<FocusInEvent>(e =>
            {
                if (e.target is VisualElement element && !string.IsNullOrEmpty(element.name))
                    data.Focus[page] = element.name;
            });
            host.Add(root);
            data.Focus.TryGetValue(page, out var name);
            var target = name == null ? null : root.Q(name);
            if (target == null || !target.enabledInHierarchy) target = Find<Button>("back");
            target.Focus();
        }

        void Map()
        {
            var nav = data.Navigation;
            var trip = nav ? nav.Trip : null;
            var graph = nav ? nav.Graph : null;
            var image = Find<Image>("map");
            image.image = data.MapTexture;
            image.style.display = image.image ? DisplayStyle.Flex : DisplayStyle.None;
            Field("graf", graph == null ? "Brak sieci drogowej" : $"{graph.NodePos.Length} węzłów · {graph.EdgeFrom.Length} odcinków");
            Field("most", data.Bridge ?? "Brak danych");
            var visits = trip == null ? "" : string.Join("  →  ", TownPassage.Visits(trip.Legs.Select(l => l.RegionId)));
            Field("wizyty", visits.Length == 0 ? "Brak wizyt" : visits);
            Field("postep", trip == null ? (nav && nav.HasPin ? "Cel na mapie" : "Nie wybrano trasy") : trip.Current < 0 ?
                "Planowanie" : $"Etap {trip.Current + 1} z {trip.Legs.Length}");
            Bind("action-dodaj-postoj", data.AddStop);
            Action remove = data.RemoveTarget;
            if (remove == null && nav && (nav.HasPin || trip != null)) remove = nav.ClearRoute;
            Bind("action-usun-cel", remove == null ? null : () => { remove(); if (root != null) Refresh(); });
            Bind("action-porownaj", data.Compare);
        }

        void Finance()
        {
            int count = data.Periods.Count;
            if (data.PeriodIndex < 0 || data.PeriodIndex >= count) data.PeriodIndex = 0;
            var period = count == 0 ? null : data.Periods[data.PeriodIndex];
            Find<Label>("period").text = period?.Name ?? "Brak okresów";
            Field("pln", Money(period?.Balance));
            Field("paliwo", Money(period?.Fuel));
            Field("wplywy", Money(period?.Income));
            Bind("action-zmien-okres", count > 1 ? () =>
            {
                data.PeriodIndex = (data.PeriodIndex + 1) % count;
                Refresh();
            } : (Action)null);
        }

        void History()
        {
            var query = Find<TextField>("query");
            query.SetValueWithoutNotify(data.Filter);
            query.RegisterValueChangedCallback(e => data.Filter = e.newValue);
            Bind("action-filtruj", Refresh);
            var rows = Find<ScrollView>("data-kwity");
            var open = Find<Button>("action-otworz");
            Logbook.Receipt selected = null;
            Button active = null;
            void Select(Logbook.Receipt entry, Button row)
            {
                active?.RemoveFromClassList("selected");
                active = row;
                active.AddToClassList("selected");
                selected = entry;
                data.Selected = entry.Id;
                Field("odbiorcy", entry.Recipient ?? "Brak danych odbiorcy");
            }
            var preferred = data.Selected;
            foreach (var item in data.Receipts)
            {
                string text = $"{item.Definition}   /   {Money(item.Payment)}";
                if (($"{text} {item.Recipient} {item.Id}").IndexOf(data.Filter.Trim(), StringComparison.OrdinalIgnoreCase) < 0) continue;
                var row = new Button { name = "receipt-" + item.Id, text = text, tooltip = item.Id.ToString() };
                row.clicked += () => Select(item, row);
                rows.Add(row);
                if (selected == null || item.Id == preferred) Select(item, row);
            }
            if (selected == null) Field("odbiorcy", data.Receipts.Count == 0 ? "Brak kwitów" : "Brak wyników");
            open.SetEnabled(selected != null && data.Open != null);
            open.clicked += () => data.Open(selected.Id);
        }
    }
}
