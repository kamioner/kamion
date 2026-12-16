using System;
using System.Globalization;

namespace Game.UI.Skins.M12
{
    // Gameplay references UI. The host passes RampSettlement.PaidReceipt?.Entry.Payment
    // and counts paid entries in DeliveryLedger.Snapshot.Deliveries outside the frame loop.
    public sealed class M12Model
    {
        static readonly CultureInfo Polish = CultureInfo.GetCultureInfo("pl-PL");
        public string Page { get; }
        public string First { get; private set; }
        public string Second { get; private set; }
        public string Result { get; private set; }
        public bool Failed { get; private set; }
        public bool Blocked { get; private set; }
        public event Action Changed;

        M12Model(string page) => Page = page;

        static string Money(decimal? value) => value.HasValue
            ? value.Value.ToString("N2", Polish) + " PLN" : "—";

        static string ReceiptResult(decimal? value)
        {
            // Long totals can wrap between thousands, keeping the final group with PLN.
            if (value is > -1000m and < 1000m || !value.HasValue) return Money(value);
            return value.Value.ToString("N2", Polish).Replace('\u00a0', ' ').Replace('\u202f', ' ') + "\u00a0PLN";
        }

        public static M12Model Receipt(decimal? payment, decimal? cost) => new("kwit")
        {
            First = Money(payment), Second = Money(cost), Result = ReceiptResult(payment - cost)
        };

        public static M12Model Feedback(string notes, int? payments) => new("ocena-klienta")
        {
            First = string.IsNullOrWhiteSpace(notes) ? "Brak uwag" : notes,
            Second = payments?.ToString(Polish) ?? "—"
        };

        public static M12Model Loading(BootRegionChoice region) => new("ladowanie")
        {
            First = string.IsNullOrWhiteSpace(region.Label) ? "Nie wybrano regionu" : region.Label,
            Second = "Przygotowanie trasy"
        };

        public void Stage(string stage, bool failed)
        {
            if (Page != "ladowanie") throw new InvalidOperationException(Page);
            Second = string.IsNullOrWhiteSpace(stage)
                ? (failed ? "Nie udało się wczytać regionu" : "Przygotowanie trasy") : stage;
            Failed = failed;
            Changed?.Invoke();
        }

        public static M12Model Streaming() => new("streaming");

        // Host supplies seam readiness and actual stop separately. Prefetch stays silent.
        public void Portal(bool ready, bool stopped)
        {
            if (Page != "streaming") throw new InvalidOperationException(Page);
            bool blocked = stopped && !ready;
            if (Blocked == blocked) return;
            Blocked = blocked;
            First = blocked ? "Wczytywanie dalszego odcinka drogi" : null;
            Changed?.Invoke();
        }
    }
}
