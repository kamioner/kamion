using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class MiniGolfOpening
    {
        public readonly struct Track
        {
            public readonly string Id;
            public readonly long AssemblyMinutes;
            public readonly IReadOnlyList<string> RequiredIds;

            public Track(string id, long assemblyMinutes, IReadOnlyList<string> requiredIds)
            {
                Id = id;
                AssemblyMinutes = assemblyMinutes;
                RequiredIds = requiredIds;
            }
        }

        public readonly struct Arrival
        {
            public readonly string PackageId;
            public readonly long Minute;

            public Arrival(string packageId, long minute)
            {
                PackageId = packageId;
                Minute = minute;
            }
        }

        public readonly struct Readiness
        {
            public readonly string TrackId;
            public readonly long? LatestArrivalMinute;
            public readonly long? ReadyMinute;
            public readonly bool OnTime;
            public readonly IReadOnlyList<string> MissingIds;

            internal Readiness(string id, long? latest, long? ready, long opening, List<string> missing)
            {
                TrackId = id;
                LatestArrivalMinute = latest;
                ReadyMinute = ready;
                OnTime = ready <= opening;
                MissingIds = missing.AsReadOnly();
            }
        }

        // One arrival per package. Unrelated deliveries do not affect assembly.
        // Invalid definitions throw. Missing scans and late finishes are valid outcomes.
        public static (CargoFit.Verdict Status, IReadOnlyList<Readiness> Results) Evaluate(
            CargoFit.Feature? declared, long openingMinute, IReadOnlyList<Track> tracks,
            IReadOnlyList<Arrival> arrivals)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (fit.Status, null);

            if (openingMinute < 0) throw new ArgumentOutOfRangeException(nameof(openingMinute));
            if (tracks == null) throw new ArgumentNullException(nameof(tracks));
            if (arrivals == null) throw new ArgumentNullException(nameof(arrivals));

            var times = new Dictionary<string, long>(StringComparer.Ordinal);
            foreach (var scan in arrivals)
            {
                if (scan.Minute < 0 || string.IsNullOrWhiteSpace(scan.PackageId))
                    throw new ArgumentException("Invalid package arrival.", nameof(arrivals));
                times.Add(scan.PackageId, scan.Minute);
            }

            var results = new List<Readiness>();
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var track in tracks)
            {
                if (string.IsNullOrWhiteSpace(track.Id) || !ids.Add(track.Id) ||
                    track.AssemblyMinutes < 0 || track.RequiredIds == null || track.RequiredIds.Count == 0)
                    throw new ArgumentException("Invalid or duplicate track.", nameof(tracks));

                var required = new HashSet<string>(StringComparer.Ordinal);
                var missing = new List<string>();
                long latest = 0;
                foreach (string id in track.RequiredIds)
                {
                    if (string.IsNullOrWhiteSpace(id) || !required.Add(id))
                        throw new ArgumentException("Invalid or duplicate package requirement.", nameof(tracks));
                    if (times.TryGetValue(id, out long minute))
                        latest = Math.Max(latest, minute);
                    else
                        missing.Add(id);
                }

                if (missing.Count > 0)
                {
                    missing.Sort(StringComparer.Ordinal);
                    results.Add(new Readiness(track.Id, null, null, openingMinute, missing));
                }
                else
                {
                    long ready = checked(latest + track.AssemblyMinutes);
                    results.Add(new Readiness(track.Id, latest, ready, openingMinute, missing));
                }
            }

            results.Sort((a, b) => string.CompareOrdinal(a.TrackId, b.TrackId));
            return (fit.Status, results.AsReadOnly());
        }
    }
}
