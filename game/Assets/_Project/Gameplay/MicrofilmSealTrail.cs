using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class MicrofilmSealTrail
    {
        public enum Issue { None, SealMismatch, Unauthorized, ReusedSeal }

        public readonly struct Entry
        {
            public readonly string Id;
            public readonly long Minute;
            public readonly string Observed;
            public readonly string Replacement;
            public readonly bool Authorized;

            public Entry(string id, long minute, string observed, string replacement = null,
                bool authorized = false)
            {
                Id = id;
                Minute = minute;
                Observed = observed;
                Replacement = replacement;
                Authorized = authorized;
            }
        }

        public readonly struct Report
        {
            public readonly string LastTrustedSeal;
            public readonly Issue Failure;
            public readonly string FirstFailureId;

            internal Report(string seal, Issue failure = Issue.None, string id = null)
            {
                LastTrustedSeal = seal;
                Failure = failure;
                FirstFailureId = id;
            }
        }

        // Entries are chronological. Only simultaneous events are ordered by ordinal ID.
        // A null replacement denotes an inspection. Malformed logs throw before replay.
        public static (CargoFit.Verdict Fit, Report? Result) Evaluate(
            CargoFit.Feature? declared, string initialSeal, IReadOnlyList<Entry> entries)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return (fit, null);

            if (string.IsNullOrWhiteSpace(initialSeal))
                throw new ArgumentException("Missing initial seal.", nameof(initialSeal));
            if (entries == null)
                throw new ArgumentNullException(nameof(entries));

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var ordered = new Entry[entries.Count];
            long previous = 0;
            for (int i = 0; i < ordered.Length; i++)
            {
                Entry e = entries[i];
                if (string.IsNullOrWhiteSpace(e.Id) || !ids.Add(e.Id))
                    throw new ArgumentException("Missing or duplicate event ID.", nameof(entries));
                if (e.Minute < previous)
                    throw new ArgumentException("Negative or decreasing minute.", nameof(entries));
                if (string.IsNullOrWhiteSpace(e.Observed) ||
                    (e.Replacement == null ? e.Authorized : string.IsNullOrWhiteSpace(e.Replacement)))
                    throw new ArgumentException("Invalid seal entry.", nameof(entries));
                previous = e.Minute;
                ordered[i] = e;
            }

            Array.Sort(ordered, (a, b) => a.Minute == b.Minute
                ? string.CompareOrdinal(a.Id, b.Id) : a.Minute.CompareTo(b.Minute));

            string current = initialSeal;
            var used = new HashSet<string>(StringComparer.Ordinal) { current };
            foreach (Entry e in ordered)
            {
                if (e.Observed != current)
                    return (fit, new Report(current, Issue.SealMismatch, e.Id));
                if (e.Replacement == null)
                    continue;
                if (!e.Authorized)
                    return (fit, new Report(current, Issue.Unauthorized, e.Id));
                if (!used.Add(e.Replacement))
                    return (fit, new Report(current, Issue.ReusedSeal, e.Id));
                current = e.Replacement;
            }
            return (fit, new Report(current));
        }
    }
}
