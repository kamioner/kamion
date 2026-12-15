using System;
using System.Collections.Generic;
using Game.UI.Navigation;
using Game.UI.Skins.M04;
using Game.Vehicle.Runtime;
using UnityEngine;

namespace Game.UI.Skins.M15
{
    // One snapshot per visit. Gameplay projects PaidClients through M04.Model.SetClients.
    public sealed class M15Model : IDisposable
    {
        public readonly string Page;
        public readonly Texture Photo;
        public string Value { get; private set; }
        public string Detail { get; private set; }
        public string Message { get; private set; }
        public bool Active { get; private set; }
        public bool CanAct { get; private set; }
        public bool CanConfirm => Active && confirm != null;
        Action toggle;
        Func<bool> confirm;
        Station station;

        M15Model(string page, Texture photo = null)
        {
            Page = page;
            Photo = photo;
        }

        static string ModelName(string id) => id == "tractor_4x2_generic" ? "TRAKT 4×2" : id;

        static string Price(decimal? pln) => pln >= 0 ? $"{pln:N2} zł" : "Brak wyceny";

        public static M15Model Salon(VehicleDataAsset offer, decimal? price,
            VehicleDataAsset current, decimal? currentPrice, Texture photo = null)
        {
            var m = new M15Model("salon", photo);
            if (!offer) return m;
            var vehicle = offer.Vehicle;
            m.Value = ModelName(vehicle.id);
            m.Detail = Price(price);
            m.CanAct = current;
            m.toggle = () =>
            {
                m.Message = m.Active ? $"Do porównania · {ModelName(current.Vehicle.id)}\n{Price(currentPrice)}" : null;
            };
            return m;
        }

        // Use the station camera only for the actual vehicle shown in the scene.
        public static M15Model ShowCurrent(NavigationService nav, VehicleBody body, decimal? price,
            VehicleDataAsset other, decimal? otherPrice)
        {
            if (!body || !nav || !nav.truck || nav.truck.GetComponentInParent<VehicleBody>() != body)
                return Salon(null, null, null, null);
            var shot = new Station(nav);
            var m = Salon(body.Data, price, other, otherPrice, shot.TractorPhoto);
            m.station = shot;
            return m;
        }

        public static M15Model Tuning(VehicleDataAsset parts, decimal? engine, decimal? gearbox,
            Action<bool> preview, Func<bool> apply)
        {
            var m = new M15Model("tuning");
            if (!parts) return m;
            var spec = parts.Vehicle;
            string motor = spec.engineId == "diesel_r6_13l_368kw" ? "Diesel R6 · 13 l · 368 kW" : spec.engineId;
            string transmission = spec.gearboxId == "amt12_od_class" ? "AMT · 12 biegów z nadbiegiem" : spec.gearboxId;
            m.Value = motor + "\n" + transmission;
            m.Detail = Price(engine >= 0 && gearbox >= 0 ? engine + gearbox : null);
            m.CanAct = preview != null;
            m.toggle = () =>
            {
                preview(m.Active);
                m.Message = m.Active ? "Podgląd zestawu" : null;
            };
            if (engine >= 0 && gearbox >= 0) m.confirm = apply;
            return m;
        }

        public static M15Model Skill(Client? client, string level, Func<bool> select)
        {
            var m = new M15Model("umiejetnosci");
            if (!client.HasValue) return m;
            var c = client.Value;
            m.Value = level ?? "Brak poziomu";
            m.Detail = $"{c.Name} · opłacone dostawy {c.Paid} / {Client.Threshold}";
            m.CanAct = c.Remaining == 0 && select != null && !string.IsNullOrWhiteSpace(level);
            m.toggle = () =>
            {
                m.Active = select();
                m.CanAct = !m.Active;
                m.Message = m.Active ? "Wybrano" : "Nie udało się wybrać";
            };
            return m;
        }

        public static M15Model Goals(IReadOnlyList<Client> clients)
        {
            var m = new M15Model("osiagniecia");
            if (clients == null || clients.Count == 0) return m;
            m.CanAct = true;
            m.toggle = () =>
            {
                var lines = new List<string>();
                int done = 0;
                foreach (var c in clients)
                {
                    if (c.Remaining == 0) done++;
                    else if (m.Active) continue;
                    lines.Add($"{c.Name} · {c.Paid} / {Client.Threshold}");
                }
                m.Value = lines.Count == 0 ? "Brak ukończonych celów" : string.Join("\n", lines);
                m.Detail = $"Ukończono {done} z {clients.Count}";
            };
            m.toggle();
            return m;
        }

        public void Act()
        {
            if (!CanAct) return;
            Active = !Active;
            toggle();
        }

        public void Confirm()
        {
            if (!CanConfirm) return;
            if (!confirm()) { Message = "Nie udało się zamontować części"; return; }
            Active = CanAct = false;
            Message = "Zamontowano";
        }

        public void Dispose()
        {
            if (Page == "tuning" && Active) Act();
            station?.Dispose();
            station = null;
        }
    }
}
