using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class BalloonMeetRadios
    {
        public enum Seal { Missing, Broken, Intact }

        public readonly struct Assignment
        {
            public readonly string Serial, TeamId;

            public Assignment(string serial, string teamId)
            {
                Serial = serial;
                TeamId = teamId;
            }
        }

        public readonly struct Suitcase
        {
            public readonly string Id, TeamId;
            public readonly Seal SealState;
            public readonly IReadOnlyList<string> Serials;

            public Suitcase(string id, string teamId, Seal sealState, IReadOnlyList<string> serials)
            {
                Id = id;
                TeamId = teamId;
                SealState = sealState;
                Serials = serials;
            }
        }

        public sealed class Report
        {
            public IReadOnlyList<Assignment> Missing { get; }
            // ExpectedTeamId is null for devices outside the allocation list.
            public IReadOnlyList<(string CaseId, string Serial, string ActualTeamId, string ExpectedTeamId)> Misassigned { get; }
            public IReadOnlyList<(string CaseId, Seal Reason)> Rejected { get; }

            internal Report(List<Assignment> missing, List<(string, string, string, string)> misassigned,
                List<(string, Seal)> rejected)
            {
                Missing = missing.AsReadOnly();
                Misassigned = misassigned.AsReadOnly();
                Rejected = rejected.AsReadOnly();
            }
        }

        static string ValidId(string id)
        {
            if (string.IsNullOrWhiteSpace(id) || id.Trim() != id)
                throw new ArgumentException("Expected a nonblank ID without surrounding whitespace.");
            return id;
        }

        // Scan order is significant. Only intact cases supply trustworthy serials.
        public static (CargoFit.Verdict Status, Report Result) Check(CargoFit.Feature? declared,
            IReadOnlyList<Assignment> assignments, IReadOnlyList<Suitcase> cases)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible) return (fit.Status, null);
            if (assignments == null) throw new ArgumentNullException(nameof(assignments));
            if (cases == null) throw new ArgumentNullException(nameof(cases));

            var expected = new SortedDictionary<string, string>(StringComparer.Ordinal);
            foreach (var item in assignments)
                expected.Add(ValidId(item.Serial), ValidId(item.TeamId));

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var scanned = new HashSet<string>(StringComparer.Ordinal);
            var wrong = new List<(string, string, string, string)>();
            var rejected = new List<(string, Seal)>();
            foreach (var bag in cases)
            {
                if (!ids.Add(ValidId(bag.Id)))
                    throw new ArgumentException("Duplicate suitcase ID.", nameof(cases));
                ValidId(bag.TeamId);
                if (bag.SealState == Seal.Broken || bag.SealState == Seal.Missing)
                {
                    rejected.Add((bag.Id, bag.SealState));
                    continue;
                }
                if (bag.SealState != Seal.Intact)
                    throw new ArgumentOutOfRangeException(nameof(cases), "Invalid seal state.");
                if (bag.Serials == null)
                    throw new ArgumentException("Missing inventory for intact suitcase.", nameof(cases));
                foreach (string serial in bag.Serials)
                {
                    if (!scanned.Add(ValidId(serial)))
                        throw new ArgumentException("Duplicate radio serial.", nameof(cases));
                    if (!expected.TryGetValue(serial, out string team) || team != bag.TeamId)
                        wrong.Add((bag.Id, serial, bag.TeamId, team));
                }
            }

            var missing = new List<Assignment>();
            foreach (var pair in expected)
                if (!scanned.Contains(pair.Key)) missing.Add(new Assignment(pair.Key, pair.Value));
            return (fit.Status, new Report(missing, wrong, rejected));
        }
    }
}
