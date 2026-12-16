using System;
using System.Collections.Generic;

namespace Game.Core
{
    /// <summary>Selects a single company's newest unambiguous save without reading files.</summary>
    public sealed class SaveCohort
    {
        public enum Part { Drive, Tractor, Ledger }
        public enum Failure { None, InvalidProfile, NoMatchingHeaders, Incomplete, Conflict }

        public readonly struct Header
        {
            public readonly string Profile;
            public readonly long Generation;
            public readonly Part Member;
            // Stable identity of the file revision, including its content fingerprint.
            public readonly string RevisionId;

            public Header(string profile, long generation, Part member, string revisionId)
            {
                Profile = profile;
                Generation = generation;
                Member = member;
                RevisionId = revisionId;
            }
        }

        public Header Drive { get; private set; }
        public Header Tractor { get; private set; }
        public Header Ledger { get; private set; }
        private bool conflict;

        private SaveCohort() { }

        // The visit travels with Drive. Resolve immutable revisions only after selecting
        // the whole generation, never by looking up the latest file for each part.
        public static bool TryRead(string profile, IEnumerable<Header> headers, Func<Header, string> read,
            out DriveCheckpoint drive, out string tractor, out string ledger)
        {
            drive = null;
            tractor = ledger = null;
            if (!TrySelect(profile, headers, out var cohort, out _) ||
                !DriveCheckpoint.TryFromJson(read(cohort.Drive), out var checkpoint)) return false;
            var vehicle = read(cohort.Tractor);
            var accounts = read(cohort.Ledger);
            if (string.IsNullOrWhiteSpace(vehicle) || string.IsNullOrWhiteSpace(accounts)) return false;
            drive = checkpoint;
            tractor = vehicle;
            ledger = accounts;
            return true;
        }

        private Header Merge(Header previous, Header incoming)
        {
            if (string.IsNullOrWhiteSpace(incoming.RevisionId) ||
                (previous.RevisionId != null && previous.RevisionId != incoming.RevisionId))
                conflict = true;
            return incoming;
        }

        public static bool TrySelect(string profile, IEnumerable<Header> headers,
            out SaveCohort selected, out Failure reason)
        {
            selected = null;
            reason = Failure.InvalidProfile;
            if (string.IsNullOrWhiteSpace(profile)) return false;

            reason = Failure.NoMatchingHeaders;
            if (headers == null) return false;
            var groups = new Dictionary<long, SaveCohort>();
            foreach (var header in headers)
            {
                if (header.Profile != profile) continue;
                if (!groups.TryGetValue(header.Generation, out var group))
                    groups.Add(header.Generation, group = new SaveCohort());

                switch (header.Member)
                {
                    case Part.Drive: group.Drive = group.Merge(group.Drive, header); break;
                    case Part.Tractor: group.Tractor = group.Merge(group.Tractor, header); break;
                    case Part.Ledger: group.Ledger = group.Merge(group.Ledger, header); break;
                }
            }

            // A late duplicate can invalidate even a previously complete generation.
            foreach (var group in groups.Values)
            {
                if (group.conflict)
                {
                    reason = Failure.Conflict;
                    continue;
                }
                if (group.Drive.RevisionId == null || group.Tractor.RevisionId == null ||
                    group.Ledger.RevisionId == null)
                {
                    if (reason != Failure.Conflict) reason = Failure.Incomplete;
                    continue;
                }
                if (selected == null || group.Drive.Generation > selected.Drive.Generation)
                    selected = group;
            }
            if (selected == null) return false;
            reason = Failure.None;
            return true;
        }
    }
}
