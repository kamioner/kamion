using System.Collections.Generic;

namespace Game.UI.Skins
{
    /// <summary>
    /// Every text of the course card, without Unity types. Trip labels have the form "ładunek · skąd → dokąd";
    /// a plain route has only a destination.
    /// </summary>
    public sealed class CourseCard
    {
        public const string PlainRoute = "Przejazd bez zlecenia", Unnamed = "Kurs bez nazwy";

        public string Heading { get; private set; }
        public string From { get; private set; }
        public string To { get; private set; }
        public string Area { get; private set; }
        public string Freight { get; private set; }
        public string Client { get; private set; }
        /// <summary>Payment, "" when there is none.</summary>
        public string Amount { get; private set; }
        /// <summary>Short text of the list row.</summary>
        public string Row { get; private set; }
        /// <summary>Right column of the list row: payment of a job, "Trasa" for a plain route.</summary>
        public string RowNote { get; private set; }

        /// <summary>Everything a player can read, for the raw-id test.</summary>
        public IEnumerable<string> Texts => new[] { Heading, From, To, Area, Freight, Client, Amount, Row, RowNote };

        public static CourseCard Job(string label, string fromPlace, string toPlace, string weight, string client, string amount)
        {
            Split(label, out var cargo, out var from, out var to);
            return new CourseCard
            {
                Heading = cargo ?? "Zlecenie przewozu",
                From = Join(from, fromPlace),
                To = to ?? toPlace,
                Area = toPlace,
                Freight = weight,
                Client = client ?? "",
                Amount = amount ?? "",
                Row = cargo == null || to == null ? to ?? toPlace : cargo + " → " + LowerFirst(to),
                RowNote = string.IsNullOrEmpty(amount) ? "Przewóz" : amount
            };
        }

        public static CourseCard Route(string label, string fromPlace, string toPlace)
        {
            string name = PlaceNames.Safe(label, toPlace ?? Unnamed);
            return new CourseCard
            {
                Heading = "Trasa", From = fromPlace, To = name, Area = toPlace, Freight = PlainRoute,
                Client = "", Amount = "", Row = name, RowNote = "Trasa"
            };
        }

        /// <summary>Where the driver is going. The HUD line is short, so the cargo and the origin are left out.</summary>
        public static string Destination(string label)
        {
            if (string.IsNullOrWhiteSpace(label)) return null;
            Split(label, out _, out _, out var to);
            return to ?? Unnamed;
        }

        public static void Split(string label, out string cargo, out string from, out string to)
        {
            cargo = from = to = null;
            if (string.IsNullOrWhiteSpace(label) || PlaceNames.LooksRaw(label)) return;
            string rest = label.Trim();
            int dot = rest.IndexOf(" · ", System.StringComparison.Ordinal);
            if (dot > 0)
            {
                cargo = rest.Substring(0, dot).Trim();
                rest = rest.Substring(dot + 3).Trim();
            }
            int arrow = rest.IndexOf('→');
            if (arrow > 0)
            {
                from = UpperFirst(rest.Substring(0, arrow).Trim());
                rest = rest.Substring(arrow + 1).Trim();
            }
            if (rest.Length > 0) to = UpperFirst(rest);
        }

        static string Join(string point, string place) =>
            point == null ? place : string.IsNullOrEmpty(place) || place == "—" ? point : point + ", " + place;

        static string UpperFirst(string s) => s.Length == 0 ? s : char.ToUpperInvariant(s[0]) + s.Substring(1);

        // "Baza Białystok" → "baza Białystok", but "DK65" stays.
        static string LowerFirst(string s) =>
            s.Length > 1 && char.IsLower(s[1]) ? char.ToLowerInvariant(s[0]) + s.Substring(1) : s;
    }
}
