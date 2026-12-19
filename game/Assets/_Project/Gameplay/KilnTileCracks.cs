using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class KilnTileCracks
    {
        public sealed class Report
        {
            public IReadOnlyList<string> NewCracks { get; }
            public IReadOnlyList<string> ExistingCracks { get; }
            public IReadOnlyList<string> MissingReports { get; }

            internal Report(HashSet<string> sent, HashSet<string> received)
            {
                var added = new List<string>();
                var existing = new List<string>();
                var missing = new List<string>();
                foreach (string id in received)
                {
                    if (sent.Contains(id)) existing.Add(id);
                    else added.Add(id);
                }
                foreach (string id in sent)
                    if (!received.Contains(id)) missing.Add(id);

                NewCracks = Sorted(added);
                ExistingCracks = Sorted(existing);
                MissingReports = Sorted(missing);
            }

            private static IReadOnlyList<string> Sorted(List<string> ids)
            {
                ids.Sort(StringComparer.Ordinal);
                return ids.AsReadOnly();
            }
        }

        // A missing report at receipt does not prove that the tile was repaired.
        // Invalid sets throw only after the pallet requirement has been met.
        public static (CargoFit.Verdict Verdict, Report Result) Compare(
            CargoFit.Feature? declared, IEnumerable<string> manifest,
            IEnumerable<string> atDispatch, IEnumerable<string> atReceipt)
        {
            var verdict = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (verdict != CargoFit.Verdict.Compatible) return (verdict, null);

            var tiles = ReadIds(manifest, nameof(manifest));
            if (tiles.Count == 0)
                throw new ArgumentException("Empty tile manifest.", nameof(manifest));

            var sent = ReadIds(atDispatch, nameof(atDispatch), tiles);
            var received = ReadIds(atReceipt, nameof(atReceipt), tiles);
            return (verdict, new Report(sent, received));
        }

        private static HashSet<string> ReadIds(IEnumerable<string> source, string parameter,
            HashSet<string> manifest = null)
        {
            if (source == null) throw new ArgumentNullException(parameter);
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (string id in source)
            {
                if (string.IsNullOrWhiteSpace(id) || id != id.Trim())
                    throw new ArgumentException("Invalid tile ID.", parameter);
                if (manifest != null && !manifest.Contains(id))
                    throw new ArgumentException("Tile outside manifest: " + id, parameter);
                if (!ids.Add(id))
                    throw new ArgumentException("Duplicate tile: " + id, parameter);
            }
            return ids;
        }
    }
}
