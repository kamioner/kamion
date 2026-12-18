using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class LaneScanHandover
    {
        public readonly struct Item
        {
            public readonly string VenueId;
            public readonly int Lane;
            public readonly string Serial;

            public Item(string venueId, int lane, string serial)
            {
                VenueId = venueId;
                Lane = lane;
                Serial = serial;
            }
        }

        public sealed class Report
        {
            public IReadOnlyList<string> Accepted { get; }
            public IReadOnlyList<string> Missing { get; }
            public IReadOnlyList<string> WrongLane { get; }
            public IReadOnlyList<string> Foreign { get; }
            public IReadOnlyList<string> Repeated { get; }
            public bool Complete => Missing.Count == 0;

            internal Report(List<string> accepted, List<string> missing, List<string> wrongLane,
                List<string> foreign, List<string> repeated)
            {
                Accepted = accepted.AsReadOnly();
                Missing = missing.AsReadOnly();
                WrongLane = wrongLane.AsReadOnly();
                Foreign = foreign.AsReadOnly();
                Repeated = repeated.AsReadOnly();
            }
        }

        // Each serial has one destination. Missing follows manifest order, other lists
        // follow scan order. Only the first occurrence is checked against the manifest.
        public static (CargoFit.Verdict Status, Report Result) Check(CargoFit.Feature? declared,
            string venueId, int lane, IReadOnlyList<Item> manifest, IReadOnlyList<string> scans)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (fit.Status, null);

            if (string.IsNullOrWhiteSpace(venueId)) throw new ArgumentException(nameof(venueId));
            if (lane <= 0) throw new ArgumentOutOfRangeException(nameof(lane));
            if (manifest == null) throw new ArgumentNullException(nameof(manifest));
            if (scans == null) throw new ArgumentNullException(nameof(scans));

            var bySerial = new Dictionary<string, Item>(StringComparer.Ordinal);
            var expected = new List<string>();
            foreach (var item in manifest)
            {
                if (string.IsNullOrWhiteSpace(item.VenueId) || string.IsNullOrWhiteSpace(item.Serial))
                    throw new ArgumentException("Missing venue or serial.", nameof(manifest));
                if (item.Lane <= 0) throw new ArgumentOutOfRangeException(nameof(manifest));
                if (!bySerial.TryAdd(item.Serial, item))
                    throw new ArgumentException("Duplicate serial.", nameof(manifest));
                if (item.VenueId == venueId && item.Lane == lane)
                    expected.Add(item.Serial);
            }
            if (expected.Count == 0)
                throw new ArgumentException("No equipment defined for this lane.", nameof(manifest));

            var seen = new HashSet<string>(StringComparer.Ordinal);
            var accepted = new List<string>();
            var wrongLane = new List<string>();
            var foreign = new List<string>();
            var repeated = new List<string>();
            foreach (string serial in scans)
            {
                if (string.IsNullOrWhiteSpace(serial))
                    throw new ArgumentException("Missing serial.", nameof(scans));
                if (!seen.Add(serial))
                    repeated.Add(serial);
                else if (!bySerial.TryGetValue(serial, out var item) || item.VenueId != venueId)
                    foreign.Add(serial);
                else if (item.Lane != lane)
                    wrongLane.Add(serial);
                else
                    accepted.Add(serial);
            }

            expected.RemoveAll(seen.Contains);
            return (fit.Status, new Report(accepted, expected, wrongLane, foreign, repeated));
        }
    }
}
