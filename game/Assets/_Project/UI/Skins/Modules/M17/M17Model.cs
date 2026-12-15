using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Game.UI.Skins.M17
{
    // Gameplay owns the dependencies. Supply a snapshot on opening or when availability changes.
    public sealed class M17Model
    {
        public const string Plan = "plan-wielu-odbiorow", Bay = "rampa-boczna",
            Stop = "wybor-miejsca", Client = "rejestr-kontrahenta";

        public sealed class Entry
        {
            public readonly string Id, Name;
            internal readonly string[] Values;
            internal readonly bool Available;
            internal readonly string Page;

            Entry(string page, string id, string name, bool available, params string[] values)
            {
                if (string.IsNullOrWhiteSpace(id) || string.IsNullOrWhiteSpace(name))
                    throw new ArgumentException("Missing station or branch");
                Page = page;
                Id = id;
                Name = name;
                Values = values;
                Available = available;
            }

            // DockModes.TryResolve / host's pickup catalog
            public static Entry Visit(string placeId, string name, bool chilled) =>
                new(Plan, placeId, name, true, name, "", chilled ? "Wymagana" : "Cysterna do mleka");

            // SideBay.CanLoad
            public static Entry Ramp(string id, string name, bool left, bool canLoad) =>
                new(Bay, id, name, canLoad, left ? "Lewa" : "Prawa", canLoad ? "Zestaw w obrysie" : "Sprawdź pozycję i dostęp");

            // StraightExit.IsClear and FuelQuote.Calculate for a full tank
            public static Entry Parking(string id, string name, bool clear, bool? left, decimal? maximum) =>
                new(Stop, id, name, clear && (!left.HasValue || maximum >= 0),
                    clear ? "Wolny na wprost" : "Zablokowany",
                    left.HasValue ? (left.Value ? "Lewa" : "Prawa") : "Tylko postój",
                    !left.HasValue ? "—" : maximum.HasValue
                        ? maximum.Value.ToString("N2", CultureInfo.GetCultureInfo("pl-PL")) + " zł" : "Brak ceny");

            // CompanyDirectory gate, simulation dates supplied by host, BackhaulIndex.Find
            public static Entry Branch(string id, string name, string dates, bool hasReturn) =>
                new(Client, id, name, hasReturn, name, string.IsNullOrWhiteSpace(dates) ? "Brak wizyt" : dates);
        }

        public string Page { get; }
        readonly Entry[] entries;
        readonly List<Entry> visits = new();
        readonly Action<string[]> submit;
        int index;
        internal Entry Current => entries.Length == 0 ? null : entries[index];
        internal bool CanCycle => entries.Length > 1;
        internal bool CanAdd => Current != null && !visits.Contains(Current);
        internal bool CanSubmit => submit != null && (Page == Plan ? visits.Count > 0 : Current?.Available == true);
        internal string Order => visits.Count == 0 ? "Dodaj pierwszą wizytę" :
            string.Join("\n", visits.Select((v, i) => $"{i + 1}. {v.Name}"));

        // Submit receives ordered place IDs, a bay ID, a parking ID or a branch key.
        public M17Model(string page, IEnumerable<Entry> options, Action<string[]> submit)
        {
            Page = page;
            entries = options.ToArray();
            if (entries.Any(e => e == null || e.Page != page))
                throw new ArgumentException("Entry does not match screen", nameof(options));
            if (entries.Select(e => e.Id).Distinct().Count() != entries.Length)
                throw new ArgumentException("Duplicate station or branch");
            this.submit = submit;
        }

        internal void Cycle()
        {
            if (CanCycle) index = (index + 1) % entries.Length;
        }

        internal void Add()
        {
            if (CanAdd) visits.Add(Current);
        }

        internal void Submit()
        {
            if (CanSubmit) submit(Page == Plan ? visits.Select(e => e.Id).ToArray() : new[] { Current.Id });
        }
    }
}
