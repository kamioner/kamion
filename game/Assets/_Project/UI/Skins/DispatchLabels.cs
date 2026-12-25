namespace Game.UI.Skins
{
    /// <summary>Player-facing labels that must stay Polish even when the catalog only has an internal key.</summary>
    public static class DispatchClient
    {
        /// <summary>
        /// OfferTerms wins. A hyphenated lowercase catalog key (<c>zaklad-wiadukt</c>) is not a company name;
        /// without a display name the board shows the same "brak danych" as a missing client.
        /// </summary>
        public static string Label(string quoteClient, string companyId)
        {
            if (!string.IsNullOrWhiteSpace(quoteClient)) return quoteClient;
            if (IsCatalogKey(companyId)) return null;
            return string.IsNullOrWhiteSpace(companyId) ? null : companyId;
        }

        public static bool IsCatalogKey(string value)
        {
            if (string.IsNullOrEmpty(value) || value.IndexOf(' ') >= 0) return false;
            bool hyphen = false;
            for (int i = 0; i < value.Length; i++)
            {
                char c = value[i];
                if (c == '-') { hyphen = true; continue; }
                if (c >= 'a' && c <= 'z') continue;
                if (c >= '0' && c <= '9') continue;
                return false;
            }
            return hyphen;
        }
    }

    public static class ReceiptMoney
    {
        static readonly System.Globalization.CultureInfo Polish = System.Globalization.CultureInfo.GetCultureInfo("pl-PL");

        /// <summary>Amount for headings and lists: grosze only when there are any.</summary>
        public static string Amount(decimal pln) =>
            pln.ToString(pln == decimal.Truncate(pln) ? "N0" : "N2", Polish) + " zł";

        public static string LastDelivery(decimal? paid) => paid.HasValue
            ? "Za ostatnią dostawę zapłaciliśmy " + Amount(paid.Value) + "." : "";

        public static string MemoryOffer(decimal bonus) => "Z pamięci  +" + Amount(bonus);
        public const string MemoryRule = "Bez GPS. Włącz go (N) lub otwórz mapę, a stracisz tylko premię.";

        public static string Line(System.Guid id, decimal payment, decimal balance, string course = null) =>
            "Pokwitowanie " + (string.IsNullOrWhiteSpace(course) ? id.ToString("N") : course) + "\nWypłacono " + payment.ToString("N2", Polish) +
            " PLN    Saldo " + balance.ToString("N2", Polish) + " PLN";
    }
}
