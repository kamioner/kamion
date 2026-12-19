using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class MicrofilmSeparation
    {
        public enum Role { Original, Backup }
        public enum Trip { First, Second }

        public readonly struct Reel
        {
            public readonly string CollectionId;
            public readonly Role Kind;
            public readonly string Number;

            public Reel(string collectionId, Role kind, string number)
            {
                CollectionId = collectionId;
                Kind = kind;
                Number = number;
            }
        }

        public readonly struct Pair
        {
            public readonly Reel Original;
            public readonly Reel Backup;

            public Pair(string collectionId, string originalNumber, string backupNumber)
            {
                Original = new Reel(collectionId, Role.Original, originalNumber);
                Backup = new Reel(collectionId, Role.Backup, backupNumber);
            }
        }

        public sealed class Report
        {
            public IReadOnlyList<(Trip Trip, Pair Pair)> Together { get; }
            public IReadOnlyList<Reel> Missing { get; }
            public bool IsSeparated => Together.Count == 0 && Missing.Count == 0;

            internal Report(List<(Trip, Pair)> together, List<Reel> missing)
            {
                Together = together.AsReadOnly();
                Missing = missing.AsReadOnly();
            }
        }

        // Invalid references are input errors. A valid but incomplete plan still gets a report.
        public static (CargoFit.Verdict Status, Report Result) Compare(
            CargoFit.Feature? declared, IEnumerable<Pair> catalog,
            IEnumerable<Reel> first, IEnumerable<Reel> second)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (status != CargoFit.Verdict.Compatible) return (status, null);
            if (catalog == null) throw new ArgumentNullException(nameof(catalog));
            if (first == null) throw new ArgumentNullException(nameof(first));
            if (second == null) throw new ArgumentNullException(nameof(second));

            var pairs = new SortedDictionary<string, Pair>(StringComparer.Ordinal);
            foreach (var pair in catalog)
            {
                string id = pair.Original.CollectionId;
                if (string.IsNullOrWhiteSpace(id) || string.IsNullOrWhiteSpace(pair.Original.Number)
                    || string.IsNullOrWhiteSpace(pair.Backup.Number))
                    throw new ArgumentException("Incomplete catalog pair.", nameof(catalog));
                pairs.Add(id, pair);
            }

            var trips = new Dictionary<(string, Role), Trip>();
            ReadManifest(first, Trip.First);
            ReadManifest(second, Trip.Second);

            var together = new List<(Trip, Pair)>();
            var missing = new List<Reel>();
            foreach (var entry in pairs)
            {
                var pair = entry.Value;
                bool original = trips.TryGetValue((entry.Key, Role.Original), out var a);
                bool backup = trips.TryGetValue((entry.Key, Role.Backup), out var b);
                if (!original) missing.Add(pair.Original);
                if (!backup) missing.Add(pair.Backup);
                if (original && backup && a == b) together.Add((a, pair));
            }
            return (status, new Report(together, missing));

            void ReadManifest(IEnumerable<Reel> manifest, Trip trip)
            {
                foreach (var reel in manifest)
                {
                    if (string.IsNullOrWhiteSpace(reel.CollectionId)
                        || !pairs.TryGetValue(reel.CollectionId, out var pair)
                        || (reel.Kind != Role.Original && reel.Kind != Role.Backup)
                        || reel.Number != (reel.Kind == Role.Original ? pair.Original : pair.Backup).Number)
                        throw new ArgumentException("Reel does not match the catalog.", nameof(manifest));

                    // Add rejects a second assignment, including one on the other trip.
                    trips.Add((reel.CollectionId, reel.Kind), trip);
                }
            }
        }
    }
}
