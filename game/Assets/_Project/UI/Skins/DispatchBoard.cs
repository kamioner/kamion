using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Game.UI.Skins
{
    public sealed class DispatchModel
    {
        public string Selected { get; private set; }
        public string[] Ids { get; private set; } = Array.Empty<string>();
        public string[] Labels { get; private set; } = Array.Empty<string>();
        public string Status { get; private set; }
        public bool CanConfirm => request != null && Selected != null && Selected != active &&
            (active == null || Array.IndexOf(Ids, active) >= 0);
        string active;
        Action<string> request;

        public bool Sync(string[] ids, string[] labels, string current, string notice, Action<string> choose)
        {
            if (Ids == ids && Labels == labels && active == current && Status == notice && request == choose)
                return false;
            Ids = ids ?? Array.Empty<string>();
            Labels = labels ?? Array.Empty<string>();
            active = current;
            Status = notice;
            request = choose;
            if (Array.IndexOf(Ids, Selected) < 0) Selected = null;
            return true;
        }

        public void Select(string id) => Selected = Array.IndexOf(Ids, id) >= 0 ? id : null;

        public bool Confirm()
        {
            if (!CanConfirm) return false;
            var id = Selected;
            Selected = null;
            request(id);
            return true;
        }
    }

    public sealed class DispatchBoard : IDisposable
    {
        readonly DispatchModel model;
        readonly Action close;
        readonly Texture map;
        readonly Station station;
        readonly PanelSettings panel;
        readonly UIDocument document;
        bool offers;

        public DispatchBoard(DispatchModel data, Action back, Texture map = null, Navigation.NavigationService nav = null)
        {
            model = data;
            this.map = map;
            if (nav) station = new Station(nav);
            close = back;
            panel = ScriptableObject.CreateInstance<PanelSettings>();
            panel.themeStyleSheet = Resources.Load<ThemeStyleSheet>("Skins/Runtime");
            panel.scaleMode = PanelScaleMode.ScaleWithScreenSize;
            panel.referenceResolution = new Vector2Int(1920, 1080);
            panel.screenMatchMode = PanelScreenMatchMode.Expand;
            panel.sortingOrder = 951;
            var host = new GameObject("Dispatch");
            host.SetActive(false);
            document = host.AddComponent<UIDocument>();
            document.panelSettings = panel;
            host.SetActive(true);
            SkinCatalog.Changed += Refresh;
            Refresh();
        }

        public void Dispose()
        {
            SkinCatalog.Changed -= Refresh;
            station?.Dispose();
            if (document) { document.gameObject.SetActive(false); UnityEngine.Object.Destroy(document.gameObject); }
            UnityEngine.Object.Destroy(panel);
        }

        public void ShowOffers() { offers = true; Refresh(); }

        void BindStation(VisualElement view)
        {
            if (station == null) return;
            view.Q<Image>("yard").image = station.Yard;
            view.Q<Label>("region").text = station.Region;
            view.Q<Label>("clock").text = station.Clock;
            if (offers) return;
            view.Q<Image>("tractor").image = station.TractorPhoto;
            view.Q<Image>("trailer").image = station.TrailerPhoto;
            view.Q<Label>("truck").text = station.Truck;
            view.Q<Label>("coupling").text = station.Trailer;
            view.Q<Label>("load").text = station.Load;
            view.Q<Label>("fuel").text = station.Fuel;
            view.Q<Label>("driving").text = station.Drive;
            view.Q<Label>("destination").text = station.Destination;
            string pickup = "Brak dostępnych załadunków";
            foreach (var id in model.Ids)
            {
                var job = station.Job(id);
                if (job == null) continue;
                pickup = job.label;
                break;
            }
            view.Q<Label>("pickup").text = pickup;
        }

        void Detail(VisualElement view, int index)
        {
            if (station == null || index < 0) return;
            var id = model.Ids[index];
            var route = station.Route(id);
            var cargo = station.Job(id);
            view.Q<Label>("number").text = id.ToUpperInvariant();
            view.Q<Label>("kind").text = cargo != null ? "Zlecenie przewozu" : "Karta trasy";
            view.Q<Label>("from").text = cargo == null ? station.Region : Station.Place(cargo.tiles[0]);
            view.Q<Label>("to").text = index < model.Labels.Length ? model.Labels[index] : id;
            view.Q<Label>("freight").text = cargo?.cargoPreset ?? "Przejazd bez zlecenia";
            view.Q<Label>("end").text = Station.Place(route?.goalTile);
        }

        public void Refresh()
        {
            var root = document.rootVisualElement;
            root.Clear();
            var view = SkinCatalog.Current.Create(offers ? "Offers" : "Base");
            root.Add(view);
            BindStation(view);
            view.Q<Label>("status").text = model.Status;
            view.Q<Button>("back").clicked += () =>
            {
                if (!offers) close();
                else { offers = false; Refresh(); }
            };
            if (!offers)
            {
                var open = view.Q<Button>("offers");
                open.clicked += ShowOffers;
                open.Focus();
                return;
            }

            var preview = view.Q<Image>("map");
            if (preview != null)
            {
                preview.image = map;
                preview.scaleMode = ScaleMode.ScaleToFit;
                if (!map) preview.style.display = DisplayStyle.None;
            }
            var choices = view.Q<ScrollView>("choices");
            var confirm = view.Q<Button>("confirm");
            confirm.clicked += () => { if (model.Confirm()) close(); };
            confirm.SetEnabled(model.CanConfirm);
            int previewIndex = Array.IndexOf(model.Ids, model.Selected);
            if (model.Ids.Length > 0) Detail(view, Math.Max(0, previewIndex));
            Button selected = null;
            for (int i = 0; i < model.Ids.Length; i++)
            {
                string id = model.Ids[i];
                int index = i;
                var b = new Button();
                var row = SkinCatalog.Current.Fragment("Departure");
                row.Q<Label>("order").text = (i + 1).ToString("00");
                row.Q<Label>("direction").text = i < model.Labels.Length ? model.Labels[i] : id;
                row.Q<Label>("service").text = station?.Job(id) != null ? "Przewóz" : "Trasa";
                b.Add(row);
                choices.Add(b);
                if (id == model.Selected) { selected = b; b.AddToClassList("selected"); }
                b.clicked += () =>
                {
                    selected?.RemoveFromClassList("selected");
                    selected = b;
                    b.AddToClassList("selected");
                    model.Select(id);
                    Detail(view, index);
                    confirm.SetEnabled(model.CanConfirm);
                };
            }
            if (model.Ids.Length == 0) choices.Add(new Label("Brak dostępnych kursów"));
            (selected ?? choices.Q<Button>() ?? view.Q<Button>("back")).Focus();
        }
    }
}
