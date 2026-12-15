using System;
using System.Globalization;
using Game.Controls;
using Game.Core.About;
using UnityEngine;
using UnityEngine.UIElements;

namespace Game.UI.Skins.M04
{
    public static class Contract
    {
        public const string Mirrors = "lusterka", Language = "jezyk", Credits = "informacje", Clients = "klienci";

        public static VisualElement Create(Skin skin, string page)
        {
            string path = "M04/" + page;
            var asset = Resources.Load<VisualTreeAsset>(skin.Root + path);
            if (!asset) asset = Resources.Load<VisualTreeAsset>("Skins/dysp/" + path);
            if (!asset) throw new FormatException(path);
            var view = asset.CloneTree();
            foreach (var sheet in new[] { "variables", "style", "M04/panel" })
            {
                var style = Resources.Load<StyleSheet>(skin.Root + sheet);
                if (!style) style = Resources.Load<StyleSheet>("Skins/dysp/" + sheet);
                if (!style) throw new FormatException(sheet);
                view.styleSheets.Add(style);
            }
            return view;
        }
    }

    // Host owns UiFocus and the panel. Keep one binder per open page.
    public sealed class Binder : IDisposable
    {
        readonly Model model;
        readonly string page;
        readonly VisualElement host;
        readonly VisualElement origin;
        VisualElement view;
        Label status;
        ScrollView scroll;
        string focus;

        public Binder(VisualElement host, string page, Model model, VisualElement origin = null)
        {
            this.host = host;
            this.page = page;
            this.model = model;
            this.origin = origin;
            Rebuild();
            SkinCatalog.Changed += Rebuild;
        }

        T Get<T>(string name) where T : VisualElement => Skin.Require<T>(view, name);

        public void Rebuild()
        {
            float offset = scroll?.scrollOffset.y ?? 0;
            scroll = null;
            view?.RemoveFromHierarchy();
            view = Contract.Create(SkinCatalog.Current, page);
            status = Get<Label>("status");
            var back = Get<Button>("action-wroc");
            back.clicked += () => { Dispose(); model.Back?.Invoke(); origin?.Focus(); };
            switch (page)
            {
                case Contract.Mirrors: Mirrors(); break;
                case Contract.Language: Language(); break;
                case Contract.Clients: Clients(); break;
                case Contract.Credits: Credits(); break;
                default: throw new ArgumentException(page);
            }
            view.RegisterCallback<FocusInEvent>(e =>
            {
                if (e.target is VisualElement item && !string.IsNullOrEmpty(item.name)) focus = item.name;
            });
            host.Add(view);
            var target = focus == null ? null : view.Q(focus);
            if (target == null || !target.enabledInHierarchy)
                target = view.Query<Button>().Where(b => b.enabledInHierarchy).First() ?? back;
            view.schedule.Execute(() =>
            {
                target.Focus();
                if (scroll != null && offset > 0) scroll.scrollOffset = new Vector2(0, offset);
            });
        }

        public void Dispose()
        {
            SkinCatalog.Changed -= Rebuild;
            view?.RemoveFromHierarchy();
        }

        void Language()
        {
            Get<Label>("data-dostepne-teksty").text = $"Polski   ·   {HudTexts.Circuit1}   ·   {HudTexts.Retarder}";
            var select = Get<Button>("action-wybierz");
            select.SetEnabled(model.ChooseLanguage != null);
            status.text = "Język tekstów gry: polski";
            select.clicked += () => model.ChooseLanguage?.Invoke("pl");
        }

        void Credits()
        {
            scroll = Get<ScrollView>("data-licencje");
            var content = Get<VisualElement>("data-autorzy");
            var next = Get<Button>("action-przewin");
            foreach (var block in model.Credits.Blocks)
            {
                if (block.Kind == AttributionBlockKind.Include)
                {
                    var text = model.Load(block.Text) ?? "[Brak tekstu licencji: " + block.Text + "]";
                    foreach (var chunk in AttributionDocument.Chunk(text, AttributionDocument.UiChunkChars))
                        content.Add(new Label(chunk));
                }
                else
                {
                    var label = new Label(block.Text);
                    if (block.Kind == AttributionBlockKind.Section) label.AddToClassList("section");
                    content.Add(label);
                }
            }
            if (content.childCount == 0) status.text = "Brak informacji o licencjach.";
            next.SetEnabled(content.childCount > 0);
            next.clicked += () =>
            {
                var bar = scroll.verticalScroller;
                bar.value = bar.value >= bar.highValue ? 0 : bar.value + scroll.contentViewport.layout.height * .9f;
            };
            scroll.verticalScroller.valueChanged += y =>
                next.text = y >= scroll.verticalScroller.highValue ? "Na początek" : "Dalej";
        }

        void Clients()
        {
            scroll = Get<ScrollView>("data-oplacone-dostawy");
            Get<Label>("data-prog-3").text = $"Oferty od {Client.Threshold} opłaconych dostaw dla klienta";
            var offers = Get<Button>("action-pokaz-oferty");
            offers.SetEnabled(false);
            status.text = "Brak klientów.";
            if (model.Clients.Count == 0) model.SelectedId = null;
            void Select(Client client, Button button)
            {
                model.SelectedId = client.Id;
                foreach (var child in scroll.contentContainer.Children())
                    child.EnableInClassList("selected", child == button);
                status.text = client.Remaining > 0 ? $"Do odblokowania: {client.Remaining}" :
                    model.Offers == null ? "Giełda niedostępna." : "Oferty odblokowane";
                offers.SetEnabled(client.Remaining == 0 && model.Offers != null);
            }
            foreach (var client in model.Clients)
            {
                var row = new Button { name = "client-" + client.Id, text = $"{client.Name}    ·    Opłacone: {client.Paid}" };
                row.clicked += () => Select(client, row);
                scroll.Add(row);
                if (client.Id == model.SelectedId) Select(client, row);
            }
            if (scroll.contentContainer.childCount > 0 && scroll.Q<Button>(className: "selected") == null)
                Select(model.Clients[0], (Button)scroll.contentContainer[0]);
            offers.clicked += () =>
            {
                foreach (var client in model.Clients)
                    if (client.Id == model.SelectedId && client.Remaining == 0)
                    {
                        model.Offers?.Invoke(client.Id);
                        return;
                    }
            };
        }

        void Mirrors()
        {
            var profile = Get<Button>("data-profil");
            var windows = Get<Button>("windows");
            var wide = Get<Button>("wide");
            var preview = Get<VisualElement>("data-podglad");
            Get<VisualElement>("data-katy");
            var yaw = Get<SliderInt>("yaw");
            var pitch = Get<SliderInt>("pitch");
            var size = Get<SliderInt>("data-rozmiar");
            const float angle = HudPreferences.MirrorAngleStep, step = HudPreferences.MirrorSizeStep;
            string Degrees(float v) => v.ToString("0.0", CultureInfo.GetCultureInfo("pl-PL")) + "°";
            void Refresh()
            {
                status.text = "";
                profile.text = model.Reverse ? "Profil: cofanie" : "Profil: jazda";
                windows.text = model.Windows ? "Okienka: włączone" : "Okienka: wyłączone";
                wide.text = model.Draft.MirrorWide ? "Szerokokątne: włączone" : "Szerokokątne: wyłączone";
                yaw.SetValueWithoutNotify(Mathf.RoundToInt(model.Yaw / angle));
                pitch.SetValueWithoutNotify(Mathf.RoundToInt(model.Pitch / angle));
                size.SetValueWithoutNotify(Mathf.RoundToInt(model.Draft.MirrorSize / step));
                yaw.label = "Na zewnątrz   " + Degrees(model.Yaw);
                pitch.label = "W dół   " + Degrees(model.Pitch);
                size.label = $"Wysokość   {model.Draft.MirrorSize * 100:0}%";
                Draw(preview, model.Draft, model.Windows);
            }
            profile.clicked += () => { model.Reverse = !model.Reverse; Refresh(); };
            windows.clicked += () => { model.Windows = !model.Windows; Refresh(); };
            wide.clicked += () => { model.Draft.MirrorWide = !model.Draft.MirrorWide; Refresh(); };
            yaw.RegisterValueChangedCallback(e => { model.Yaw = e.newValue * angle; Refresh(); });
            pitch.RegisterValueChangedCallback(e => { model.Pitch = e.newValue * angle; Refresh(); });
            size.RegisterValueChangedCallback(e => { model.Draft.MirrorSize = e.newValue * step; Refresh(); });
            Get<Button>("action-resetuj").clicked += () => { model.Reset(); Refresh(); };
            Get<Button>("action-ustaw").clicked += () => { model.Apply(model.Draft, model.Windows); status.text = "Zastosowano ustawienia"; };
            Refresh();
        }

        static void Draw(VisualElement preview, HudPrefsData data, bool windows)
        {
            preview.Clear();
            DesktopHudLayout.Solve(new DesktopHudInput
            {
                Width = 2560, Height = 1440, Strip = true, Extended = data.Detail == HudDetail.Extended,
                MirrorLeft = windows, MirrorRight = windows, MirrorAspect = DesktopHudLayout.DefaultMirrorAspect,
                MirrorWide = data.MirrorWide, MirrorSize = data.MirrorSize,
                MirrorDrop = data.MirrorDrop, MirrorInset = data.MirrorInset
            }, out var layout);
            void Box(Rect r)
            {
                var box = new VisualElement();
                box.style.left = Length.Percent(r.x / 25.6f);
                box.style.bottom = Length.Percent(r.y / 14.4f);
                box.style.width = Length.Percent(r.width / 25.6f);
                box.style.height = Length.Percent(r.height / 14.4f);
                preview.Add(box);
            }
            Box(layout.Strip);
            if (layout.ShowMirrorLeft) Box(layout.MirrorLeft);
            if (layout.ShowMirrorRight) Box(layout.MirrorRight);
            if (layout.ShowMirrorWide) { Box(layout.MirrorWideLeft); Box(layout.MirrorWideRight); }
        }
    }
}
