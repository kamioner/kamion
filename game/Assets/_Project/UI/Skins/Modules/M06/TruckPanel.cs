using System;
using System.Globalization;
using Game.Vehicle.Physics;
using UnityEngine;
using UnityEngine.UIElements;

namespace Game.UI.Skins.M06
{
    public sealed class TruckPanel : IDisposable
    {
        static readonly CultureInfo Pl = CultureInfo.GetCultureInfo("pl-PL");
        static readonly string[] Templates = { "ciagnik", "serwis", "tankowanie", "manifest" };
        readonly TruckModel model;
        readonly VisualElement host;
        readonly Action close;
        VisualElement view;
        bool expanded, fromTractor;
        public TruckPage Page { get; private set; }

        public TruckPanel(VisualElement parent, TruckModel data, TruckPage page, Action back)
        {
            host = parent;
            model = data;
            Page = page;
            close = back;
            Refresh();
            SkinCatalog.Changed += Refresh;
        }

        public void Dispose()
        {
            SkinCatalog.Changed -= Refresh;
            view?.RemoveFromHierarchy();
            view = null;
        }

        void Exit()
        {
            Dispose();
            close?.Invoke();
        }

        static string Number(double n) => n.ToString("N1", Pl);
        static string Money(decimal? n) => n?.ToString("N2", Pl) + " zł";

        static string Loads(WheelGroup group)
        {
            var loads = new string[group.Axles.Length];
            for (int i = 0; i < loads.Length; i++)
            {
                double force = 0;
                foreach (var wheel in group.Wheels)
                    if (wheel.AxleIndex == i) force += wheel.StaticLoad;
                loads[i] = Number(force / 1000);
            }
            return string.Join(" / ", loads) + " kN";
        }

        public void Refresh()
        {
            var skin = SkinCatalog.Current;
            string path = "M06/" + Templates[(int)Page];
            var template = Resources.Load<VisualTreeAsset>(skin.Root + path) ??
                Resources.Load<VisualTreeAsset>("Skins/dysp/" + path);
            if (!template) throw new FormatException(path);
            var next = template.CloneTree();
            next.styleSheets.Add(Resources.Load<StyleSheet>(skin.Root + "variables"));
            next.styleSheets.Add(Resources.Load<StyleSheet>(skin.Root + "style"));
            next.styleSheets.Add(Resources.Load<StyleSheet>("Skins/dysp/M06/panel"));
            if (skin.Info.id != "dysp" && Resources.Load<StyleSheet>(skin.Root + "M06/panel") is StyleSheet extra)
                next.styleSheets.Add(extra);

            void Field(string key, string value) =>
                Skin.Require<Label>(next, "data-" + key).text = string.IsNullOrWhiteSpace(value) ? "Brak danych" : value;
            Button Bind(string name, Action run, bool enabled = true)
            {
                var button = Skin.Require<Button>(next, name);
                button.SetEnabled(enabled);
                button.clicked += () => { if (view == next && button.enabledInHierarchy) run(); };
                return button;
            }

            Button primary, back;
            if (Page == TruckPage.Fuel)
                back = Bind("action-przerwij", () => { model.FinishFuel(false); Exit(); });
            else
                back = Bind("back", () =>
                {
                    if (!fromTractor) { Exit(); return; }
                    fromTractor = false;
                    Page = TruckPage.Tractor;
                    Refresh();
                });

            switch (Page)
            {
                case TruckPage.Tractor:
                    var cab = model.Cab;
                    Field("stan", cab.HasValue ? (cab.Value.EngineRunning ? "Pracuje" : "Wyłączony") : null);
                    Field("paliwo", cab?.FuelCapacityLitres > 0 ?
                        Number(cab.Value.FuelLitres) + " / " + Number(cab.Value.FuelCapacityLitres) + " l" : null);
                    Field("szkody", model.Damage);
                    primary = Bind("action-wybierz-serwis", () =>
                    {
                        fromTractor = true;
                        Page = TruckPage.Service;
                        Refresh();
                    });
                    break;
                case TruckPage.Service:
                    Field("usterki", model.Diagnostics);
                    Field("wycena", model.RepairPln.HasValue ? Money(model.RepairPln) : "Brak wyceny");
                    primary = Bind("action-zatwierdz", () =>
                    {
                        if (model.ConfirmRepair()) Exit();
                        else Refresh();
                    }, model.CanRepair);
                    break;
                case TruckPage.Fuel:
                    var quote = model.Quote;
                    Field("litry", quote.HasValue ? Number(quote.Value.AddedLitres) + " l" : null);
                    Field("stala-cena-z-danych", model.UnitPrice > 0 ? Money(model.UnitPrice) + "/l" : "Brak ceny");
                    Field("koszt", quote.HasValue ? Money(quote.Value.CostPln) : "Brak wyceny");
                    primary = Bind("action-tankuj", () =>
                    {
                        if (model.FinishFuel(true)) Exit();
                        else Refresh();
                    }, model.CanBuy);
                    break;
                default:
                    var rig = model.Rig;
                    var trailer = rig?.Coupled == true ? rig.Trailer : null;
                    var name = trailer?.Def.id == "curtainsider_tridem_13_6" ? "Firanka 13,6 m" : trailer?.Def.id;
                    Field("naczepa", trailer != null ? name : rig == null ? null : "Nie podłączono");
                    Field("masa", rig == null ? null : Number(rig.Tractor.MassProps.Mass + (trailer?.Mass ?? 0)) + " kg");
                    Field("osie", rig == null ? null : expanded ?
                        "Ciągnik\n" + Loads(rig.Tractor.Group) + (trailer == null ? "" : "\nNaczepa\n" + Loads(trailer.Group)) :
                        rig.Tractor.Group.Axles.Length + (trailer == null ? "" : " + " + trailer.Group.Axles.Length));
                    Field("chlodnia", trailer == null ? null : model.Refrigeration);
                    primary = Bind("action-obejrzyj-rozklad", () => { expanded = !expanded; Refresh(); }, rig != null);
                    if (expanded) primary.text = "Ukryj naciski statyczne";
                    break;
            }
            var focused = view?.panel?.focusController.focusedElement as Button;
            var target = focused != null && view.Contains(focused) ? next.Q<Button>(focused.name) : null;
            view?.RemoveFromHierarchy();
            view = next;
            host.Add(view);
            if (target == null || !target.enabledInHierarchy) target = primary.enabledInHierarchy ? primary : back;
            target.Focus();
        }
    }
}

