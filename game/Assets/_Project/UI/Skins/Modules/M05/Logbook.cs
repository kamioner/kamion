using System;
using System.Collections.Generic;
using Game.UI.Navigation;
using UnityEngine;

namespace Game.UI.Skins.M05
{
    public enum Page { Map, Finance, Day, History }

    // One instance per profile. Gameplay projects its snapshots on open / change.
    public sealed class Logbook
    {
        public sealed class Period
        {
            public string Name;
            public decimal? Balance, Fuel, Income;
        }

        public sealed class Receipt
        {
            public Guid Id;
            public string Definition, Recipient;
            public decimal? Payment;
        }

        public readonly List<Period> Periods = new List<Period>();
        public readonly List<Receipt> Receipts = new List<Receipt>();
        public int PeriodIndex;
        public string Filter = "";
        public Guid Selected;
        public int? SimulationDay;
        public decimal? Closing;
        public Action<int> Details;
        public Action<Guid> Open;
        public NavigationService Navigation;
        public Texture MapTexture;
        public string Bridge;
        public Action AddStop, Compare, RemoveTarget;
        public Action Back;
        internal readonly Dictionary<Page, string> Focus = new Dictionary<Page, string>();

        public void SetDay(int simulationDay, decimal observedClosingPln)
        {
            SimulationDay = simulationDay;
            Closing = observedClosingPln;
        }

        // DeliveryLedger.Snapshot is in Game.Gameplay, which references Game.UI.
        public void ReadLedger<T>(decimal balance, IEnumerable<T> deliveries,
            Func<T, Guid> id, Func<T, string> definition, Func<T, decimal?> payment,
            Func<T, string> recipient = null)
        {
            Receipts.Clear();
            decimal paid = 0;
            foreach (var delivery in deliveries)
            {
                var value = payment(delivery);
                if (!value.HasValue) continue;
                paid += value.Value;
                Receipts.Add(new Receipt { Id = id(delivery), Definition = definition(delivery),
                    Payment = value, Recipient = recipient?.Invoke(delivery) });
            }
            Periods.Clear();
            Periods.Add(new Period { Name = "Cała historia", Balance = balance, Income = paid });
        }
    }
}
