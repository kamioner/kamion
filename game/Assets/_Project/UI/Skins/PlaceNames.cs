using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace Game.UI.Skins
{
    /// <summary>Shape of Resources/Nav/place_names.authored.json: player-facing names for tile ids and client ids.</summary>
    [Serializable]
    public sealed class PlaceNamesData
    {
        [Serializable]
        public sealed class Entry { public string id, name; }

        public string schema;
        public Entry[] places = Array.Empty<Entry>();
        // An empty client name means "not named yet": the card hides the line (names belong to the career department).
        public Entry[] clients = Array.Empty<Entry>();
    }

    /// <summary>Turns internal ids into names a player can read. An unknown id gives a general name, never the id.</summary>
    public sealed class PlaceNames
    {
        public const string Schema = "truck-sim-pl/place-names/1";
        public const string Unknown = "Podlasie";

        // dw678-06, ETAP2-POWROT, Dw678 06, Cargo24t, snake_case, "Podlasie 063-107", "Mońki 02"
        static readonly Regex Raw = new Regex(
            @"\b[A-Za-z]+\d*-\d{2,3}\b|\b[A-Za-z]{3,}\d+-[A-Za-z]|\b(?:Dw|Dk|dw|dk)\d|\b(?:Cargo|Gross)\d|\w_\w|\b\d{3}[- ]\d{3}\b|\s0\d$",
            RegexOptions.CultureInvariant);

        readonly Dictionary<string, string> places = new Dictionary<string, string>(StringComparer.Ordinal);
        readonly Dictionary<string, string> clients = new Dictionary<string, string>(StringComparer.Ordinal);

        public PlaceNames(PlaceNamesData data)
        {
            Fill(places, data?.places);
            Fill(clients, data?.clients);
        }

        static void Fill(Dictionary<string, string> target, PlaceNamesData.Entry[] entries)
        {
            if (entries == null) return;
            foreach (var entry in entries)
                if (!string.IsNullOrWhiteSpace(entry?.id) && !string.IsNullOrWhiteSpace(entry.name))
                    target[entry.id] = entry.name.Trim();
        }

        public bool Knows(string tile) => tile != null && places.ContainsKey(tile);

        public string Place(string tile) =>
            string.IsNullOrEmpty(tile) ? "—" : places.TryGetValue(tile, out var name) ? name : Unknown;

        /// <summary>Display name of a client id, null while it has none.</summary>
        public string Client(string id) => id != null && clients.TryGetValue(id, out var name) ? name : null;

        /// <summary>True for text that shows an internal id. Used by tests and as the last guard for labels.</summary>
        public static bool LooksRaw(string text) =>
            !string.IsNullOrEmpty(text) && (DispatchClient.IsCatalogKey(text) || Raw.IsMatch(text));

        public static string Safe(string text, string fallback) =>
            string.IsNullOrWhiteSpace(text) || LooksRaw(text) ? fallback : text;
    }
}
