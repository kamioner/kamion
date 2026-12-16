using System;
using System.Collections.Generic;
using System.Globalization;
using Game.UI.Navigation;

namespace Game.UI.Skins.M16
{
    // Host projects Gameplay snapshots here. No polling in the driving loop.
    public sealed class M16Model
    {
        static readonly CultureInfo Polish = CultureInfo.GetCultureInfo("pl-PL");
        public readonly string Page;
        internal string Status, Detail;
        internal readonly List<(string Id, string Label, decimal? Margin)> Offers = new();
        internal readonly List<BootRegionChoice> Regions = new();
        internal Action Join, Leave;
        internal Action<string> Map;
        internal Func<decimal, bool> Save;
        internal NavigationService Navigation;
        internal decimal? Goal, Revenue;
        internal string Draft = "";
        internal bool Connected, Comparing, Requested;
        internal int Selected;
        internal event Action Changed;

        M16Model(string page) => Page = page;
        internal static string Money(decimal? amount) => amount?.ToString("N2", Polish) + (amount.HasValue ? " PLN" : "—");

        public static M16Model Network() => new("siec");

        public void Session(bool connected, string connection, IReadOnlyList<string> participants,
            Action join, Action leave)
        {
            Connected = connected;
            Status = connection;
            Detail = participants?.Count > 0 ? string.Join("\n", participants) : "Brak uczestników";
            Join = join;
            Leave = leave;
            Changed?.Invoke();
        }

        public static M16Model Provinces(IEnumerable<BootRegionChoice> choices, Action<string> openMap)
        {
            var model = new M16Model("wojewodztwa") { Map = openMap };
            if (choices != null) model.Regions.AddRange(choices);
            return model;
        }

        // Payments from DeliveryLedger.Read().Deliveries, excluding opening balance.
        public static M16Model Target(decimal? goal, IEnumerable<decimal?> payments, Func<decimal, bool> save)
        {
            var model = new M16Model("cel-przychodu") { Goal = goal, Save = save,
                Draft = goal?.ToString(Polish) ?? "" };
            if (payments != null)
            {
                model.Revenue = 0;
                foreach (var payment in payments) model.Revenue += payment ?? 0;
            }
            return model;
        }

        internal bool Amount(out decimal amount) =>
            decimal.TryParse(Draft, NumberStyles.AllowDecimalPoint, Polish, out amount)
            && amount > 0 && decimal.Round(amount, 2) == amount && amount != Goal;

        // ids = BackhaulIndex.Find(deliveryCompanyId, baseCompanyId).
        public static M16Model Freight(string branch, IReadOnlyList<string> ids, NavigationService nav,
            Func<string, decimal?> margin)
        {
            var model = new M16Model("fracht-powrotny") { Status = branch, Navigation = nav };
            if (ids != null && nav && nav.TripIds != null)
                foreach (var id in ids)
                {
                    int i = Array.IndexOf(nav.TripIds, id);
                    if (i >= 0 && !string.IsNullOrEmpty(id))
                        model.Offers.Add((id, nav.TripLabels != null && i < nav.TripLabels.Length
                            ? nav.TripLabels[i] : id, margin?.Invoke(id)));
                }
            return model;
        }

        public bool CanRequest => !Requested && Offers.Count > 0 && Navigation &&
            Navigation.RequestTrip != null && !Navigation.TripChoicesPlanning && !Navigation.TripPlanning &&
            Navigation.TripIds != null && Array.IndexOf(Navigation.TripIds, Offers[Selected].Id) >= 0;
    }
}
