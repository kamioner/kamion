using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Game.UI.Skins.M01
{
    // Attach to a dedicated container. Dispose before entering the driving scene.
    public sealed class MenuBinder : IDisposable
    {
        static readonly string[] Paths = { "tytul", "wybor-regionu", "nowy-profil", "profile" };
        readonly VisualElement root;
        readonly MenuModel model;
        readonly string[] focus = new string[Paths.Length];
        VisualElement tree;
        string error;
        public Page Current { get; private set; }

        public MenuBinder(VisualElement container, MenuModel data, Page page = Page.Title)
        {
            root = container;
            model = data;
            Show(page);
            SkinCatalog.Changed += Refresh;
        }

        public void Dispose()
        {
            SkinCatalog.Changed -= Refresh;
            tree?.RemoveFromHierarchy();
            tree = null;
        }

        public void Refresh() => Show(Current);

        public void Show(Page page)
        {
            var skin = SkinCatalog.Current;
            string path = "M01/" + Paths[(int)page];
            var asset = Resources.Load<VisualTreeAsset>(skin.Root + path)
                ?? Resources.Load<VisualTreeAsset>("Skins/dysp/" + path);
            if (!asset) throw new FormatException(path);
            var view = asset.CloneTree();
            foreach (var file in new[] { "variables", "style", "M01/menu" })
                view.styleSheets.Add(Resources.Load<StyleSheet>(skin.Root + file)
                    ?? Resources.Load<StyleSheet>("Skins/dysp/" + file));

            void Text(string name, string value) => Skin.Require<Label>(view, "data-" + name).text = value;
            Button first = null;
            Button Bind(string name, Action action)
            {
                var button = Skin.Require<Button>(view, "action-" + name);
                button.SetEnabled(action != null);
                if (action != null)
                {
                    first ??= button;
                    button.clicked += () =>
                    {
                        if (view != tree) return;
                        focus[(int)page] = button.name;
                        action();
                    };
                }
                return button;
            }

            switch (page)
            {
                case Page.Title:
                    var o = model.Options;
                    Text("profil", model.ActiveCompany);
                    Text("swiatlo", StartMenuOptions.LightingLabels[o.Lighting]);
                    Text("jakosc", "Jakość · " + o.Tier);
                    Text("fps", o.Fps > 0 ? o.Fps + " FPS" : QualitySettings.vSyncCount > 0 ? "VSync" : "Bez limitu FPS");
                    Bind("wznow", model.Resume);
                    Bind("region", () => Show(Page.Regions));
                    Bind("plac", model.Yard);
                    Bind("profile", () => Show(Page.Profiles));
                    Bind("opcje", model.Settings);
                    Bind("wyjdz", model.Quit);
                    break;
                case Page.Regions:
                    bool any = model.RegionIndex >= 0;
                    var r = any ? model.Regions[model.RegionIndex] : default;
                    Text("grupa", any ? string.IsNullOrEmpty(r.Group) ? "Regiony" : r.Group : "Brak regionów");
                    Text("dostepnosc", any ? r.Label + "\n" + r.Detail : "");
                    Text("tranzyt", !any ? "" : r.NoStart ? "Odcinek tylko do przejazdu" :
                        r.Available && r.Start != null ? "Start dostępny" : BootMenu.RegionMissingLabel);
                    Bind("jedz", r.Available && r.Start != null ? model.Drive : null);
                    Bind("zmien-grupe", model.MultipleGroups ? () => { model.NextGroup(); Refresh(); } : null);
                    bool more = false;
                    foreach (var item in model.Regions)
                        if (item.Group == r.Group && item.Id != r.Id) more = true;
                    Bind("nastepny", more ? () => { model.NextRegion(); Refresh(); } : null);
                    Bind("wroc", () => Show(Page.Title));
                    break;
                case Page.Profiles:
                    bool exists = model.CareerIndex >= 0;
                    var c = exists ? model.Careers[model.CareerIndex] : default;
                    Text("firma", exists ? c.Company : "Brak profili");
                    Text("saldo", exists ? "Saldo · " + c.Balance : "");
                    Text("ostatnia-jazda", exists ? "Ostatnia jazda · " + c.LastDrive : "");
                    Bind("wybierz", exists && model.SelectCareer != null ? () =>
                    {
                        model.Select();
                        if (tree == view) Show(Page.Title);
                    } : null);
                    Bind("nastepny", model.Careers.Count > 1 ? () => { model.NextCareer(); Refresh(); } : null);
                    Bind("dodaj", () => Show(Page.NewProfile));
                    Bind("wroc", () => Show(Page.Title));
                    break;
                case Page.NewProfile:
                    var driver = Skin.Require<TextField>(view, "data-kierowca");
                    var company = Skin.Require<TextField>(view, "data-nazwa-jednej-firmy");
                    driver.SetValueWithoutNotify(model.Driver);
                    company.SetValueWithoutNotify(model.Company);
                    var message = Skin.Require<Label>(view, "error");
                    message.text = error;
                    var create = Bind("utworz", () =>
                    {
                        error = model.CreateCareer(model.Driver.Trim(), model.Company.Trim());
                        if (!string.IsNullOrEmpty(error)) message.text = error;
                        else ClearDraft();
                    });
                    void Changed()
                    {
                        model.Driver = driver.value;
                        model.Company = company.value;
                        create.SetEnabled(model.CreateCareer != null && !string.IsNullOrWhiteSpace(model.Driver)
                            && !string.IsNullOrWhiteSpace(model.Company));
                    }
                    driver.RegisterValueChangedCallback(_ => Changed());
                    company.RegisterValueChangedCallback(_ => Changed());
                    Changed();
                    if (model.CreateCareer == null) message.text = "Tworzenie profili jest niedostępne.";
                    Bind("anuluj", ClearDraft);
                    void ClearDraft()
                    {
                        error = model.Driver = model.Company = "";
                        if (tree == view) Show(Page.Profiles);
                    }
                    break;
            }

            tree?.RemoveFromHierarchy();
            tree = view;
            Current = page;
            root.Add(view);
            view.RegisterCallback<FocusInEvent>(evt =>
            {
                for (var el = evt.target as VisualElement; el != null && el != view; el = el.parent)
                    if (el is Button || el is TextField) { focus[(int)page] = el.name; break; }
            });
            var key = focus[(int)page];
            var target = key == null ? null : view.Q(key);
            if (target == null || !target.enabledSelf)
                target = page == Page.NewProfile ? view.Q<TextField>("data-kierowca") : first;
            target?.Focus();
        }
    }
}
