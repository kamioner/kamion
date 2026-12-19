using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class MicrofilmTrayLoad
    {
        public sealed class Result
        {
            public IReadOnlyList<(string TrayId, long GrossG, IReadOnlyList<string> CassetteIds)> Layout { get; }
            public IReadOnlyList<string> SkippedIds { get; }

            internal Result((string, long, IReadOnlyList<string>)[] layout, List<string> skipped)
            {
                Layout = Array.AsReadOnly(layout);
                SkippedIds = skipped.AsReadOnly();
            }
        }

        // Both sequences are ordered. Each cassette starts its search at the first tray.
        public static (CargoFit.Verdict Status, Result Load) Pack(
            CargoFit.Feature? declared,
            IReadOnlyList<(string Id, int Slots, long TareG, long MaxGrossG)> trays,
            IReadOnlyList<(string Id, long MassG)> cassettes)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (status != CargoFit.Verdict.Compatible) return (status, null);
            if (trays == null) throw new ArgumentNullException(nameof(trays));
            if (cassettes == null) throw new ArgumentNullException(nameof(cassettes));

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var contents = new List<string>[trays.Count];
            var layout = new (string TrayId, long GrossG, IReadOnlyList<string> CassetteIds)[trays.Count];
            for (int i = 0; i < trays.Count; i++)
            {
                var tray = trays[i];
                if (string.IsNullOrWhiteSpace(tray.Id) || !ids.Add(tray.Id))
                    throw new ArgumentException("Expected unique nonblank tray IDs.", nameof(trays));
                if (tray.Slots <= 0 || tray.TareG < 0 || tray.MaxGrossG <= 0 || tray.TareG > tray.MaxGrossG)
                    throw new ArgumentOutOfRangeException(nameof(trays));

                contents[i] = new List<string>();
                layout[i] = (tray.Id, tray.TareG, contents[i].AsReadOnly());
            }

            ids.Clear();
            var skipped = new List<string>();
            foreach (var cassette in cassettes)
            {
                if (string.IsNullOrWhiteSpace(cassette.Id) || !ids.Add(cassette.Id))
                    throw new ArgumentException("Expected unique nonblank cassette IDs.", nameof(cassettes));
                if (cassette.MassG <= 0) throw new ArgumentOutOfRangeException(nameof(cassettes));

                int i = 0;
                for (; i < trays.Count; i++)
                {
                    var tray = trays[i];
                    // Compare headroom before addition, even at long.MaxValue.
                    if (contents[i].Count == tray.Slots || cassette.MassG > tray.MaxGrossG - layout[i].GrossG)
                        continue;

                    contents[i].Add(cassette.Id);
                    layout[i].GrossG += cassette.MassG;
                    break;
                }
                if (i == trays.Count) skipped.Add(cassette.Id);
            }
            return (status, new Result(layout, skipped));
        }
    }
}
