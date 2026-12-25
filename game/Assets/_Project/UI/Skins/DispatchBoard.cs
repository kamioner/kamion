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
        public readonly struct Offer
        {
            public readonly string Client, Destination, Freight, Amount;
            public Offer(string client, string destination, string freight, decimal? paymentPln)
            {
                Client = string.IsNullOrWhiteSpace(client) ? "" : client;
                Destination = destination;
                Freight = freight;
                Amount = paymentPln.HasValue ? ReceiptMoney.Amount(paymentPln.Value) : "";
            }
        }

        public Func<string, Offer?> ReadOffer { get; set; }
        public bool Accepted { get; private set; }
        string pending, notice, rejection;
        public string Status => pending != null ? "Trwa potwierdzanie…" :
            Selected == null ? notice :
            Selected == active ? "Kurs jest już aktywny" :
            active != null && Array.IndexOf(Ids, active) < 0 ? "Najpierw zakończ aktywny kurs" :
            request == null ? "Wybór kursu jest niedostępny" : rejection ?? notice;
        public bool CanConfirm => pending == null && request != null && Selected != null && Selected != active &&
            (active == null || Array.IndexOf(Ids, active) >= 0);
        string active;
        Action<string> request;

        public bool Sync(string[] ids, string[] labels, string current, string notice, Action<string> choose)
        {
            Accepted = pending != null && pending == current;
            if (pending == null && Ids == ids && Labels == labels && active == current && this.notice == notice && request == choose)
                return false;
            Ids = ids ?? Array.Empty<string>();
            Labels = labels ?? Array.Empty<string>();
            active = current;
            if (pending != null)
            {
                rejection = Accepted ? null : "Nie przyjęto kursu. Spróbuj ponownie.";
                pending = null;
            }
            this.notice = notice;
            request = choose;
            if (Array.IndexOf(Ids, Selected) < 0) Select(null);
            return true;
        }

        public void Select(string id)
        {
            if (pending != null) return;
            if (id != Selected) rejection = null;
            Selected = Array.IndexOf(Ids, id) >= 0 ? id : null;
        }

        public static string NextRoute(string[] ids, int current, Predicate<string> ordinary)
        {
            for (int i = (current + 1) % (ids.Length + 1); i < ids.Length; i++)
                if (ordinary(ids[i])) return ids[i];
            return null;
        }

        // RequestTrip returns void. Sync observes the actual trip after the synchronous request.

        public bool Confirm()
        {
            if (!CanConfirm) return false;
            pending = Selected;
            request(pending);
            return true;
        }
    }

    public sealed class DispatchBoard : IDisposable
    {
        readonly DispatchModel model;
        readonly Action close;
        readonly Texture map;
        readonly Station station;
        readonly Func<string, (string client, decimal? paymentPln)> terms;
        readonly Action abandon;
        readonly Func<string> activeCargo;
        readonly PanelSettings panel;
        readonly UIDocument document;
        bool offers, confirmingAbandon;

        public DispatchBoard(DispatchModel data, Action back, Texture map = null, Navigation.NavigationService nav = null,
            Func<string, (string client, decimal? paymentPln)> terms = null,
            Action abandon = null, Func<string> activeCargo = null)
        {
            model = data;
            this.map = map;
            this.terms = terms;
            this.abandon = abandon;
            this.activeCargo = activeCargo;
            if (nav)
            {
                station = new Station(nav);
                model.ReadOffer = ReadOffer;
            }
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
            if (station != null) model.ReadOffer = null;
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
            view.Q<Label>("pickup").text = station.Pickup(model.Ids);
        }

        DispatchModel.Offer? ReadOffer(string id)
        {
            var job = station.Job(id);
            if (job == null) return null;
            var quote = terms?.Invoke(id);
            var client = DispatchClient.Label(quote?.client ?? PlaceCatalog.Current.Client(job.companyId), job.companyId);
            var payment = quote?.paymentPln ?? (job.agreedGrosz > 0 ? (decimal?)job.AgreedPln : null);
            var freight = Enum.TryParse<Game.Vehicle.Runtime.CargoPreset>(job.cargoPreset, out var preset)
                ? Game.Vehicle.Runtime.CargoPresets.DisplayNamePl(preset) : "Ładunek";
            return new DispatchModel.Offer(client, Station.Place(job.goalTile), freight, payment);
        }

        CourseCard Card(int index)
        {
            var id = model.Ids[index];
            var label = index < model.Labels.Length ? model.Labels[index] : null;
            var offer = model.ReadOffer?.Invoke(id);
            if (!offer.HasValue)
                return CourseCard.Route(label, station?.Region, Station.Place(station?.Route(id)?.goalTile));
            var tiles = station?.Job(id)?.tiles;
            return CourseCard.Job(label, tiles?.Length > 0 ? Station.Place(tiles[0]) : station?.Region,
                offer.Value.Destination, offer.Value.Freight, offer.Value.Client, offer.Value.Amount);
        }

        void Detail(VisualElement view, int index)
        {
            var card = Card(index);
            view.Q<Label>("amount").text = card.Amount;
            view.Q<Label>("kind").text = card.Heading;
            view.Q<Label>("from").text = card.From;
            view.Q<Label>("to").text = card.To;
            view.Q<Label>("freight").text = card.Freight;
            view.Q<Label>("end").text = card.Area;
            view.Q<Button>("confirm").text = model.ReadOffer?.Invoke(model.Ids[index]) != null ? "Przyjmij zlecenie" : "Wyznacz trasę";
            var termsLabel = view.Q<Label>("terms");
            termsLabel.style.display = card.Client.Length > 0 ? DisplayStyle.Flex : DisplayStyle.None;
            termsLabel.text = "Klient: " + card.Client;
        }

        // Paid work first. Selection and Labels keep the indices of the model.
        int[] Order()
        {
            var order = new int[model.Ids.Length];
            int count = 0;
            for (int pass = 0; pass < 2; pass++)
                for (int i = 0; i < order.Length; i++)
                    if ((model.ReadOffer?.Invoke(model.Ids[i]) != null) == (pass == 0)) order[count++] = i;
            return order;
        }

        public void Refresh()
        {
            var root = document.rootVisualElement;
            root.Clear();
            var view = SkinCatalog.Current.Create(offers ? "Offers" : "Base");
            root.Add(view);
            BindStation(view);
            view.Q<Label>("status").text = model.Status;
            BindAbandon(view);
            view.Q<Button>("back").clicked += () =>
            {
                confirmingAbandon = false;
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
            // Reserve the document height even when the destination or terms wrap.
            var table = choices.parent;
            choices.style.flexShrink = 1;
            choices.style.minHeight = 0;
            confirm.parent.RegisterCallback<GeometryChangedEvent>(e =>
                table.style.bottom = table.parent.layout.height - e.newRect.yMin + 12);
            bool CanAccept() => model.CanConfirm && string.IsNullOrEmpty(activeCargo?.Invoke());
            var termsLabel = new Label { name = "terms" };
            termsLabel.style.width = Length.Percent(99);
            confirm.parent.Insert(confirm.parent.IndexOf(confirm), termsLabel);
            // A rejection can arrive between the two presses of a double click.
            confirm.RegisterCallback<PointerDownEvent>(e =>
            {
                if (e.clickCount > 1) e.StopImmediatePropagation();
            }, TrickleDown.TrickleDown);
            confirm.clicked += () =>
            {
                if (!CanAccept() || !model.Confirm()) return;
                confirm.SetEnabled(false);
                choices.SetEnabled(false);
                view.Q<Label>("status").text = model.Status;
            };
            confirm.SetEnabled(CanAccept());
            int previewIndex = Array.IndexOf(model.Ids, model.Selected);
            var order = Order();
            if (order.Length > 0) Detail(view, previewIndex >= 0 ? previewIndex : order[0]);
            Button selected = null;
            for (int i = 0; i < order.Length; i++)
            {
                int index = order[i];
                string id = model.Ids[index];
                var card = Card(index);
                var b = new Button();
                var row = SkinCatalog.Current.Fragment("Departure");
                row.Q<Label>("order").text = (i + 1).ToString("00");
                row.Q<Label>("direction").text = card.Row;
                row.Q<Label>("service").text = card.RowNote;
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
                    view.Q<Label>("status").text = model.Status;
                    confirm.SetEnabled(CanAccept());
                };
            }
            if (model.Ids.Length == 0) choices.Add(new Label("Brak dostępnych kursów"));
            (selected ?? choices.Q<Button>() ?? view.Q<Button>("back")).Focus();
            if (selected != null)
            {
                // Show the whole selected row once the list has its size.
                var target = selected;
                choices.schedule.Execute(() => { if (target.panel != null) choices.ScrollTo(target); });
            }
        }

        void BindAbandon(VisualElement view)
        {
            if (abandon == null || string.IsNullOrEmpty(activeCargo?.Invoke()))
            {
                confirmingAbandon = false;
                return;
            }
            var status = view.Q<Label>("status");
            var host = status?.parent;
            if (host == null) return;
            var row = new VisualElement { name = "abandon-row" };
            row.style.flexDirection = FlexDirection.Row;
            var action = new Button { name = "abandon", text = confirmingAbandon ? "Potwierdź porzucenie" : "Porzuć kurs" };
            action.clicked += () =>
            {
                if (!confirmingAbandon)
                {
                    confirmingAbandon = true;
                    status.text = "Porzucić aktywny kurs? Brak zapłaty i bez kary.";
                    Refresh();
                    return;
                }
                confirmingAbandon = false;
                abandon();
                Refresh();
            };
            row.Add(action);
            if (confirmingAbandon)
            {
                status.text = "Porzucić aktywny kurs? Brak zapłaty i bez kary.";
                var cancel = new Button { name = "abandon-cancel", text = "Anuluj" };
                cancel.clicked += () =>
                {
                    confirmingAbandon = false;
                    Refresh();
                };
                row.Add(cancel);
            }
            host.Insert(host.IndexOf(status) + 1, row);
        }
    }
}
