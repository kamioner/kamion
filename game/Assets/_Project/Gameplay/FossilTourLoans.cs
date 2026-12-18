using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class FossilTourLoans
    {
        public readonly struct Stay
        {
            public readonly string SpecimenId, HostId;
            public readonly long Unload, Pickup;

            public Stay(string specimenId, string hostId, long unload, long pickup)
            {
                SpecimenId = specimenId;
                HostId = hostId;
                Unload = unload;
                Pickup = pickup;
            }
        }

        public readonly struct Consent
        {
            public readonly string Id, SpecimenId, HostId;
            public readonly long From, Until;

            public Consent(string id, string specimenId, string hostId, long from, long until)
            {
                Id = id;
                SpecimenId = specimenId;
                HostId = hostId;
                From = from;
                Until = until;
            }
        }

        public readonly struct Coverage
        {
            public readonly string SpecimenId;
            public readonly (long From, long Until)? FirstGap;
            public bool Covered => !FirstGap.HasValue;

            internal Coverage(string specimenId, (long, long)? firstGap)
            {
                SpecimenId = specimenId;
                FirstGap = firstGap;
            }
        }

        // One stay per specimen. Invalid definitions throw after the cargo gate.
        // Times are absolute simulation minutes in half-open intervals.
        public static (CargoFit.Verdict Status, IReadOnlyList<Coverage> Results) Check(
            CargoFit.Feature? declared, IReadOnlyList<Stay> stays, IReadOnlyList<Consent> consents)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (fit.Status, null);

            if (stays == null) throw new ArgumentNullException(nameof(stays));
            if (consents == null) throw new ArgumentNullException(nameof(consents));
            if (stays.Count == 0) throw new ArgumentException("No specimens.", nameof(stays));

            var bySpecimen = new Dictionary<string, List<Consent>>(StringComparer.Ordinal);
            foreach (var stay in stays)
            {
                Validate(stay.SpecimenId, stay.HostId, stay.Unload, stay.Pickup);
                bySpecimen.Add(stay.SpecimenId, new List<Consent>());
            }

            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var consent in consents)
            {
                Validate(consent.SpecimenId, consent.HostId, consent.From, consent.Until);
                if (string.IsNullOrWhiteSpace(consent.Id) || !ids.Add(consent.Id))
                    throw new ArgumentException("Missing or duplicate consent ID.", nameof(consents));
                if (!bySpecimen.TryGetValue(consent.SpecimenId, out var periods))
                    throw new ArgumentException("Unknown specimen.", nameof(consents));
                periods.Add(consent);
            }

            var results = new Coverage[stays.Count];
            for (int i = 0; i < stays.Count; i++)
            {
                var stay = stays[i];
                results[i] = FindCoverage(stay, bySpecimen[stay.SpecimenId]);
            }
            return (fit.Status, Array.AsReadOnly(results));
        }

        private static void Validate(string specimen, string host, long from, long until)
        {
            if (string.IsNullOrWhiteSpace(specimen) || string.IsNullOrWhiteSpace(host))
                throw new ArgumentException("Missing specimen or host ID.");
            if (from < 0 || until <= from)
                throw new ArgumentOutOfRangeException(nameof(from), "Expected 0 <= from < until.");
        }

        private static Coverage FindCoverage(Stay stay, List<Consent> periods)
        {
            periods.Sort((a, b) => a.From != b.From
                ? a.From.CompareTo(b.From)
                : string.CompareOrdinal(a.Id, b.Id));

            // cursor is the first uncovered minute. No endpoint arithmetic, even at long.MaxValue.
            long cursor = stay.Unload;
            foreach (var period in periods)
            {
                if (period.HostId != stay.HostId || period.Until <= cursor) continue;
                if (period.From > cursor)
                    return new Coverage(stay.SpecimenId, (cursor, Math.Min(period.From, stay.Pickup)));
                cursor = period.Until;
                if (cursor >= stay.Pickup) return new Coverage(stay.SpecimenId, null);
            }
            return new Coverage(stay.SpecimenId, (cursor, stay.Pickup));
        }
    }
}
