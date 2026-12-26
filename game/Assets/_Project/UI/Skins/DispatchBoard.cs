using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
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
        public bool Rejected => rejection != null;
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

        public bool Confirm() => ConfirmWith(request);

        internal bool ConfirmWith(Action<string> choose)
        {
            if (!CanConfirm || choose == null) return false;
            pending = Selected;
            choose(pending);
            return true;
        }
    }

    public sealed class DispatchBoard : IDisposable
    {
        readonly DispatchModel model;
        readonly Action close;
        readonly Texture map;
        readonly Station station;
        readonly Navigation.NavigationService navigation;
        readonly Func<string, (string client, decimal? paymentPln)> terms;
        readonly Action abandon;
        readonly Func<string> activeCargo;
        readonly PanelSettings panel;
        readonly UIDocument document;
        readonly List<PanelEventHandler> handlers = new List<PanelEventHandler>();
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
                navigation = nav;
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

        string firstJob;

        public void ShowOffers(string firstCourse = null)
        {
            firstJob = firstCourse;
            offers = true;
            if (firstJob != null) model.Select(firstJob);
            Refresh();
        }

        // The Toolkit button can have focus before uGUI has created the panel's
        // submit target. Restore that target once it exists, as in MainMenuView.
        public void KeepFocus()
        {
            var events = EventSystem.current;
            if (!events || events.alreadySelecting || events.currentSelectedGameObject) return;
            var target = document.rootVisualElement.panel;
            if (target?.focusController?.focusedElement == null) return;
            events.GetComponentsInChildren(false, handlers);
            foreach (var handler in handlers)
            {
                if (handler.panel != target) continue;
                events.SetSelectedGameObject(handler.gameObject);
                break;
            }
        }

        /// <summary>Selects an offer and puts the focus on "Jadę": one press takes the course.</summary>
        public bool Propose(string id)
        {
            model.Select(id);
            if (model.Selected != id) return false;
            offers = true;
            Refresh();
            return true;
        }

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
                offer.Value.Destination, offer.Value.Freight, offer.Value.Client, offer.Value.Amount,
                PlaceCatalog.Preview(id)?.CardRoad);
        }

        void Detail(VisualElement view, int index)
        {
            var card = Card(index);
            view.Q<Label>("amount").text = card.Amount;
            view.Q<Label>("kind").text = card.Heading;
            view.Q<Label>("from").text = card.From;
            view.Q<Label>("to").text = card.To;
            view.Q<Label>("freight").text = card.Freight;
            view.Q<Label>("road").text = card.Road;
            view.Q<Label>("road-caption").style.display = view.Q<Label>("road").style.display =
                card.Road.Length > 0 ? DisplayStyle.Flex : DisplayStyle.None;
            ShowRoute(view, PlaceCatalog.Preview(model.Ids[index]));
            var id = model.Ids[index];
            bool job = model.ReadOffer?.Invoke(id) != null;
            var history = navigation?.OfferHistory?.Invoke(id) ?? default;
            bool offer = job && history.bonus > 0 && navigation?.RequestMemoryTrip != null &&
                string.IsNullOrEmpty(activeCargo?.Invoke());
            var confirm = view.Q<Button>("confirm");
            confirm.text = !job ? "Wyznacz trasę" : offer ? "Jadę z GPS" : "Jadę";
            confirm.style.width = Length.Percent(offer ? 47 : 99);
            var memory = view.Q<Button>("memory");
            memory.style.display = view.Q<Label>("memory-rule").style.display = offer ? DisplayStyle.Flex : DisplayStyle.None;
            if (offer) memory.text = ReceiptMoney.MemoryOffer(history.bonus.Value);
            var termsLabel = view.Q<Label>("terms");
            termsLabel.style.display = card.Client.Length > 0 ? DisplayStyle.Flex : DisplayStyle.None;
            termsLabel.text = "Klient: " + card.Client;
            if (history.lastPayment.HasValue) termsLabel.text += "\n" + ReceiptMoney.LastDelivery(history.lastPayment);
        }

        // The whole route from A to B replaces the map of the surroundings when it is known.
        void ShowRoute(VisualElement view, CoursePreview preview)
        {
            var around = view.Q<Image>("map");
            around.parent.Q<RouteMap>()?.RemoveFromHierarchy();
            around.style.display = preview == null && map ? DisplayStyle.Flex : DisplayStyle.None;
            view.Q<Label>("map-title").text = preview == null ? "Mapa okolicy" : "Trasa kursu";
            if (preview != null) around.parent.Add(new RouteMap(preview, SkinCatalog.Current));
        }

        // Plain routes belong to the GPS map. A standalone board can also supply its own list.
        List<int> Order()
        {
            var jobs = new List<int>();
            for (int i = 0; i < model.Ids.Length; i++)
                if (model.ReadOffer == null || model.ReadOffer(model.Ids[i]) != null) jobs.Add(i);
            return jobs;
        }

        void NoOffers(VisualElement view, Button confirm)
        {
            var choices = view.Q<ScrollView>("choices");
            choices.style.display = view.Q(className: "columns").style.display = DisplayStyle.None;
            var back = view.Q<Button>("back");
            var panel = confirm.parent;
            bool canGuide = navigation && navigation.GuideToPickup != null && navigation.NearbyPickup != null &&
                navigation.CargoOfferStatus == Navigation.NavText.CargoOutside &&
                string.IsNullOrEmpty(navigation.ActiveCargoId);
            var (job, edge) = canGuide ? navigation.NearbyPickup() : default;
            if (job == null || edge <= 0)
            {
                panel.style.display = DisplayStyle.None;
                back.Focus();
                return;
            }
            // The pickup card replaces the empty list, its status and the return to the work plan.
            choices.parent.style.display = DisplayStyle.None;
            CourseCard.Split(job.label, out var cargo, out var place, out _);
            panel.Clear();
            panel.style.display = DisplayStyle.Flex;
            panel.style.flexDirection = FlexDirection.Column;
            var title = new Label(place ?? Station.Place(job.tiles[0]));
            title.AddToClassList("heading");
            panel.Add(title);
            panel.Add(new Label(cargo + " · do załadunku " + PayoutCard.Metres(edge)));
            confirm.text = "Prowadź";
            confirm.clicked += () =>
            {
                Navigation.FullMapView.HandleBack();
                navigation.GuideToPickup(job);
            };
            panel.Add(confirm);
            // Opening the board releases the previous canvas' selection this frame.
            confirm.schedule.Execute(confirm.Focus);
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
                open.clicked += () => ShowOffers();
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
            var order = Order();
            if (firstJob == null && order.Count == 0)
            {
                NoOffers(view, confirm);
                return;
            }
            // Reserve the document height even when the destination or terms wrap.
            var table = choices.parent;
            if (firstJob != null)
            {
                table.style.display = DisplayStyle.None;
                var status = view.Q<Label>("status");
                confirm.parent.Insert(confirm.parent.IndexOf(confirm), status);
                status.style.width = Length.Percent(99);
                status.style.display = model.Rejected ? DisplayStyle.Flex : DisplayStyle.None;
            }
            choices.style.flexShrink = 1;
            choices.style.minHeight = 0;
            // The first offer has the entire list column to itself. Keep the cab in the photograph clear.
            var cardPanel = confirm.parent;
            var chart = preview.parent;
            cardPanel.RegisterCallback<GeometryChangedEvent>(e =>
            {
                if (firstJob == null)
                {
                    table.style.bottom = table.parent.layout.height - e.newRect.yMin + 12;
                    return;
                }
                if (chart.Q<RouteMap>() == null) return;
                const float top = 108, gap = 16, minChart = 360;
                if (e.newRect.yMin < top + gap + minChart) return;
                chart.style.left = e.newRect.xMin;
                chart.style.right = StyleKeyword.Auto;
                chart.style.width = e.newRect.width;
                chart.style.top = top;
                chart.style.bottom = chart.parent.layout.height - e.newRect.yMin + gap;
            });
            bool CanAccept() => model.CanConfirm && string.IsNullOrEmpty(activeCargo?.Invoke());
            var termsLabel = new Label { name = "terms" };
            termsLabel.style.width = Length.Percent(99);
            confirm.parent.Insert(confirm.parent.IndexOf(confirm), termsLabel);
            var rule = new Label(ReceiptMoney.MemoryRule) { name = "memory-rule" };
            rule.style.width = Length.Percent(99);
            rule.style.fontSize = 19;
            rule.style.display = DisplayStyle.None;
            var documentPanel = confirm.parent;
            documentPanel.Add(rule);
            var actions = new VisualElement();
            actions.style.flexDirection = FlexDirection.Row;
            actions.style.width = Length.Percent(99);
            documentPanel.Add(actions);
            actions.Add(confirm);
            var memory = new Button { name = "memory" };
            memory.style.display = DisplayStyle.None;
            memory.style.marginTop = 18;
            memory.style.flexGrow = 1;
            memory.style.fontSize = 24;
            memory.style.unityTextAlign = TextAnchor.MiddleCenter;
            actions.Add(memory);
            // A rejection can arrive between the two presses of a double click.
            actions.RegisterCallback<PointerDownEvent>(e =>
            {
                if (e.clickCount > 1) e.StopImmediatePropagation();
            }, TrickleDown.TrickleDown);
            void Accept(bool fromMemory)
            {
                if (!CanAccept() || !(fromMemory ? model.ConfirmWith(navigation?.RequestMemoryTrip) : model.Confirm())) return;
                confirm.SetEnabled(false);
                memory.SetEnabled(false);
                choices.SetEnabled(false);
                view.Q<Label>("status").text = model.Status;
            }
            confirm.clicked += () => Accept(false);
            memory.clicked += () => Accept(true);
            confirm.SetEnabled(CanAccept());
            memory.SetEnabled(CanAccept());
            int previewIndex = Array.IndexOf(model.Ids, model.Selected);
            if (firstJob != null)
            {
                if (previewIndex >= 0 && model.Selected == firstJob)
                {
                    Detail(view, previewIndex);
                    confirm.Focus();
                }
                else confirm.SetEnabled(false);
                return;
            }
            // One job is always marked, so a single press on "Jadę" is enough.
            if (!order.Contains(previewIndex) && order.Count > 0 && model.ReadOffer?.Invoke(model.Ids[order[0]]) != null)
            {
                model.Select(model.Ids[order[0]]);
                previewIndex = Array.IndexOf(model.Ids, model.Selected);
                view.Q<Label>("status").text = model.Status;
                confirm.SetEnabled(CanAccept());
                memory.SetEnabled(CanAccept());
            }
            if (order.Count > 0) Detail(view, previewIndex >= 0 ? previewIndex : order[0]);
            Button selected = null;
            for (int i = 0; i < order.Count; i++)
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
                    memory.SetEnabled(CanAccept());
                };
            }
            if (model.Ids.Length == 0) choices.Add(new Label("Brak dostępnych kursów"));
            (selected != null && confirm.enabledSelf ? confirm : selected ?? choices.Q<Button>() ?? view.Q<Button>("back")).Focus();
            if (selected != null)
            {
                // Show the whole selected row once the list has its size.
                var target = selected;
                choices.schedule.Execute(() => { if (target.panel != null) choices.ScrollTo(target); }).StartingIn(50);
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
