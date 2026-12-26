using System;
using System.Collections.Generic;
using System.Globalization;

namespace Game.UI.Skins
{
    /// <summary>
    /// Texts of the payout screen, without Unity types. A value the game does not know stays null and its line is left
    /// out: the screen never shows a guess.
    /// </summary>
    public sealed class PayoutCard
    {
        static readonly CultureInfo Polish = CultureInfo.GetCultureInfo("pl-PL");
        // The driver can move up to 1.5 km from the pickup before CourseFinale cancels it.
        // Prepare the four bearings for each displayed distance once, outside the drive.
        static readonly string[] Sides = { "przed Tobą", "za Tobą", "po prawej", "po lewej" };
        static readonly string[] PickupLines = BuildPickupLines();

        static string[] BuildPickupLines()
        {
            var lines = new string[(40 + 26) * Sides.Length]; // 5..200 by 5, then 250..1500 by 50
            for (int i = 0; i < lines.Length; i += Sides.Length)
            {
                int step = i / Sides.Length + 1;
                string distance = Metres(step <= 40 ? step * 5 : 200 + (step - 40) * 50);
                for (int side = 0; side < Sides.Length; side++)
                    lines[i + side] = "Załadunek: " + distance + ", " + Sides[side] + ".";
            }
            return lines;
        }

        // ---- finished course ----
        public bool JustPaid;
        public string Course, Freight, DockResult;
        public decimal Payment;
        public decimal? MemoryBonus;
        /// <summary>Null when no fuel was booked for the course.</summary>
        public decimal? FuelCost;
        public decimal? FuelLitres;
        /// <summary>False when the game was loaded on the way: time, distance and fuel cover only the rest.</summary>
        public bool Whole = true;
        public double? Km, Seconds;

        // ---- company ----
        public string Company;
        public decimal? Balance;
        /// <summary>The payment was read back from the save file.</summary>
        public bool Saved;
        /// <summary>Client of the finished course and its better offer.</summary>
        public string Client;
        public int ClientPaid, ClientNeeded;
        public decimal? ClientOfferPay;
        public string ClientOffer;

        // ---- next course ----
        public string NextTitle, NextClient, NextAbout;
        public decimal? NextPay;
        public decimal? NextLastPayment, NextBonus;
        public double NextMetres;
        public bool NextRegular, WayBack;

        public string Heading => JustPaid ? "Kurs zakończony" : "Ostatni kurs";
        // The ledger payment already includes any memory bonus. Older receipts can lack a fuel entry.
        public decimal? Profit => Payment - FuelCost;
        public string AmountLabel => !Profit.HasValue ? "Zapłata za kurs" : Profit < 0 ? "Strata" : "Zysk";
        public string Amount
        {
            get
            {
                decimal value = decimal.Round(Profit ?? Payment, 2, MidpointRounding.AwayFromZero);
                return (value > 0 ? "+" : value < 0 ? "−" : "") + Money(Math.Abs(value));
            }
        }

        public string Breakdown => !FuelCost.HasValue ? "" :
            ReceiptMoney.Amount(Payment) + " za kurs\n" + ReceiptMoney.Amount(FuelCost.Value) +
            (Whole ? " za paliwo" : " za paliwo od wczytania gry");

        public string DockLine => JustPaid && !string.IsNullOrWhiteSpace(DockResult) ? DockResult : null;

        public IReadOnlyList<(string Name, string Value)> Lines
        {
            get
            {
                var lines = new List<(string, string)>();
                if (MemoryBonus > 0) lines.Add(("W tym premia za kurs z pamięci", Money(MemoryBonus.Value)));
                else if (MemoryBonus == 0) lines.Add(("Kurs z pamięci", "GPS włączony · bez premii"));
                if (FuelCost.HasValue && FuelLitres.HasValue)
                    lines.Add((Whole ? "Paliwo" : "Paliwo od wczytania gry", FuelLitres.Value.ToString("0.0", Polish) + " l"));
                if (Km.HasValue && Km.Value >= 0.05)
                    lines.Add((Whole ? "Droga" : "Droga od wczytania gry", Km.Value.ToString("0.0", Polish) + " km"));
                if (Seconds.HasValue && Seconds.Value >= 1)
                    lines.Add((Whole ? "Czas" : "Czas od wczytania gry", Duration(Seconds.Value)));
                return lines;
            }
        }

        public string CompanyLine => (string.IsNullOrWhiteSpace(Company) ? "Firma" : Company) +
            (Balance.HasValue ? "   ·   Saldo " + Money(Balance.Value) : "");

        public string SaveLine => !Saved ? "Nie potwierdzono zapisu" : JustPaid ? "Zapisano" : "Wypłata w historii";

        /// <summary>Why the next delivery for this client matters. "" when nothing is waiting there.</summary>
        public string Goal
        {
            get
            {
                if (string.IsNullOrWhiteSpace(Client) || !ClientOfferPay.HasValue || string.IsNullOrWhiteSpace(ClientOffer))
                    return "";
                string offer = LowerFirst(ClientOffer) + " za " + Money(ClientOfferPay.Value);
                int left = ClientNeeded - ClientPaid;
                if (left > 0)
                    return $"{Client}: {ClientPaid} z {ClientNeeded} dostaw. Jeszcze {left} i dostaniesz zlecenie: {offer}.";
                return ClientPaid == ClientNeeded && JustPaid
                    ? $"{Client}: jesteś stałym przewoźnikiem. Nowe zlecenie: {offer}." : "";
            }
        }

        public bool HasNext => !string.IsNullOrWhiteSpace(NextTitle) && NextPay.HasValue;
        public string NextLine => HasNext ? NextTitle + " · " + ReceiptMoney.Amount(NextPay.Value) + " za kurs" : "";

        public string NextNote
        {
            get
            {
                if (!HasNext) return "";
                var parts = new List<string>();
                if (!string.IsNullOrWhiteSpace(NextClient))
                    parts.Add((NextRegular ? "Stały klient: " : "Klient: ") + NextClient + ".");
                if (NextLastPayment.HasValue && !string.IsNullOrWhiteSpace(NextClient))
                    parts.Add(ReceiptMoney.LastDelivery(NextLastPayment));
                else if (!string.IsNullOrWhiteSpace(NextAbout)) parts.Add(NextAbout.Trim());
                parts.Add(NextMetres <= 0 ? "Załadunek w tym miejscu." : "Załadunek " + Metres(NextMetres) + " dalej.");
                if (NextBonus > 0) parts.Add(ReceiptMoney.MemoryRule);
                else if (WayBack) parts.Add("Wracasz drogą, którą już znasz.");
                return string.Join(" ", parts);
            }
        }

        public static string Money(decimal value) => value.ToString("N2", Polish) + " zł";

        /// <summary>Steps of 5 m (50 m from 200 m), never "0 m" before the place.</summary>
        public static string Metres(double metres)
        {
            double step = metres < 200 ? 5 : 50;
            return ((int)(Math.Max(1, Math.Ceiling(metres / step)) * step)).ToString(Polish) + " m";
        }

        public static int ElapsedMinutes(double seconds) =>
            seconds < 60 ? 0 : (int)Math.Min(int.MaxValue, Math.Round(seconds / 60));

        public static string Duration(double seconds)
        {
            if (seconds < 60) return "poniżej minuty";
            int minutes = ElapsedMinutes(seconds);
            return minutes < 60 ? minutes + " min" : minutes / 60 + " h " + (minutes % 60).ToString("00") + " min";
        }

        /// <summary>"Palety · magazyn → zakład" gives "Palety → zakład".</summary>
        public static string Title(string label)
        {
            if (string.IsNullOrWhiteSpace(label)) return null;
            int dot = label.IndexOf(" · ", StringComparison.Ordinal), arrow = label.IndexOf('→');
            if (dot <= 0 || arrow <= dot) return label.Trim();
            return label.Substring(0, dot).Trim() + " → " + label.Substring(arrow + 1).Trim();
        }

        /// <summary>The line shown between "Biorę" and the accepted course.</summary>
        public static string PickupHint(double toEdgeM, double bearingDeg)
        {
            if (toEdgeM <= 0) return "Miejsce załadunku. Zatrzymaj zestaw.";
            double angle = Math.IEEERemainder(bearingDeg, 360);
            int side = Math.Abs(angle) <= 45 ? 0 : Math.Abs(angle) >= 135 ? 1 : angle > 0 ? 2 : 3;
            if (toEdgeM <= 1500)
            {
                int step = toEdgeM <= 200 ? (int)Math.Ceiling(toEdgeM / 5) : 40 + (int)Math.Ceiling((toEdgeM - 200) / 50);
                return PickupLines[(Math.Max(step, 1) - 1) * Sides.Length + side];
            }
            return "Załadunek: " + Metres(toEdgeM) + ", " + Sides[side] + ".";
        }

        static string LowerFirst(string s) =>
            s.Length > 1 && char.IsLower(s[1]) ? char.ToLowerInvariant(s[0]) + s.Substring(1) : s;
    }
}
