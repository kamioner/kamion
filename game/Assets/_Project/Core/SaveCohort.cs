using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;

namespace Game.Core
{
    /// <summary>Selects a single company's newest unambiguous save without reading files.</summary>
    public sealed class SaveCohort
    {
        public enum Part { Drive, Tractor, Ledger }
        public enum Failure { None, InvalidProfile, NoMatchingHeaders, Incomplete, Conflict }
        public enum Integrity { Unknown, LegacyWithoutFingerprint, Verified, Mismatch }

        const string Prefix = "sha256:";

        // Use as RevisionId at publication, never recompute the expected ID on load.
        public static string Fingerprint(string content)
        {
            using var sha = SHA256.Create();
            var bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(content));
            return Prefix + BitConverter.ToString(bytes).Replace("-", "").ToLowerInvariant();
        }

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
            => TryRead(profile, headers, read, out drive, out tractor, out ledger, out _);

        public static bool TryRead(string profile, IEnumerable<Header> headers, Func<Header, string> read,
            out DriveCheckpoint drive, out string tractor, out string ledger, out Integrity integrity)
        {
            integrity = Integrity.Unknown;
            drive = null;
            tractor = ledger = null;
            if (!TrySelect(profile, headers, out var cohort, out _)) return false;
            var json = read(cohort.Drive);
            var vehicle = read(cohort.Tractor);
            var accounts = read(cohort.Ledger);
            if (string.IsNullOrWhiteSpace(json) || string.IsNullOrWhiteSpace(vehicle) ||
                string.IsNullOrWhiteSpace(accounts)) return false;

            var ids = new[] { cohort.Drive.RevisionId, cohort.Tractor.RevisionId, cohort.Ledger.RevisionId };
            if (Array.Exists(ids, id => id.StartsWith(Prefix, StringComparison.OrdinalIgnoreCase)))
            {
                // A partially protected generation must never fall back to legacy.
                integrity = Integrity.Mismatch;
                if (ids[0] != Fingerprint(json) || ids[1] != Fingerprint(vehicle) ||
                    ids[2] != Fingerprint(accounts)) return false;
                integrity = Integrity.Verified;
            }
            else integrity = Integrity.LegacyWithoutFingerprint;

            if (!DriveCheckpoint.TryFromJson(json, out var checkpoint)) return false;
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
