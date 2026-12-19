using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class MiniGolfClubs
    {
        public enum Kind { Correct, WrongCrate, Foreign, Duplicate }

        public sealed class Report
        {
            public IReadOnlyList<(string Serial, string ScannedCrate, string Home, Kind Kind)> Events { get; }
            public IReadOnlyList<(string Serial, string Home)> Missing { get; }
            public int Returned { get; }

            internal Report(List<(string, string, string, Kind)> events,
                List<(string, string)> missing, int returned)
            {
                Events = events.AsReadOnly();
                Missing = missing.AsReadOnly();
                Returned = returned;
            }
        }

        // A known club counts once even if misplaced. Foreign serials have no home.
        public static (CargoFit.Verdict Status, Report Result) Reconcile(
            CargoFit.Feature? declared,
            IReadOnlyList<(string Serial, string Home)> inventory,
            IReadOnlyList<(string Serial, string Crate)> scans)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (fit.Status, null);

            if (inventory == null) throw new ArgumentNullException(nameof(inventory));
            if (scans == null) throw new ArgumentNullException(nameof(scans));

            var homes = new SortedDictionary<string, string>(StringComparer.Ordinal);
            foreach (var club in inventory)
            {
                Validate(club.Serial, club.Home, nameof(inventory));
                homes.Add(club.Serial, club.Home);
            }

            var seen = new HashSet<string>(StringComparer.Ordinal);
            var events = new List<(string, string, string, Kind)>();
            foreach (var scan in scans)
            {
                Validate(scan.Serial, scan.Crate, nameof(scans));
                bool known = homes.TryGetValue(scan.Serial, out string home);
                Kind kind = !seen.Add(scan.Serial) ? Kind.Duplicate
                    : !known ? Kind.Foreign
                    : home == scan.Crate ? Kind.Correct : Kind.WrongCrate;
                events.Add((scan.Serial, scan.Crate, home, kind));
            }

            var missing = new List<(string, string)>();
            foreach (var club in homes)
                if (!seen.Contains(club.Key))
                    missing.Add((club.Key, club.Value));

            return (fit.Status, new Report(events, missing, homes.Count - missing.Count));
        }

        private static void Validate(string serial, string crate, string parameter)
        {
            if (string.IsNullOrWhiteSpace(serial) || string.IsNullOrWhiteSpace(crate))
                throw new ArgumentException("Serial and crate IDs are required.", parameter);
        }
    }
}
