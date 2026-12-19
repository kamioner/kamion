using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class BalloonMeetTeams
    {
        public sealed class Team
        {
            public string Id { get; }
            public IReadOnlyList<string> Expected { get; }
            public IReadOnlyList<string> Manifest { get; }

            public Team(string id, IReadOnlyList<string> expected, IReadOnlyList<string> manifest)
            {
                Id = id;
                Expected = expected;
                Manifest = manifest;
            }
        }

        public sealed class Report
        {
            public string TeamId { get; }
            public IReadOnlyList<string> Missing { get; }
            public IReadOnlyList<string> Foreign { get; }
            public bool Complete => Missing.Count == 0 && Foreign.Count == 0;

            internal Report(string id, HashSet<string> expected, HashSet<string> manifest)
            {
                TeamId = id;
                Missing = Difference(expected, manifest);
                Foreign = Difference(manifest, expected);
            }
        }

        // CargoFit takes precedence. Invalid definitions throw only for a compatible course.
        public static (CargoFit.Verdict Status, IReadOnlyList<Report> Reports) Compare(
            CargoFit.Feature? declared, IReadOnlyList<Team> teams)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (fit.Status, null);

            if (teams == null) throw new ArgumentNullException(nameof(teams));
            var ids = new HashSet<string>(StringComparer.Ordinal);
            var expectedIds = new HashSet<string>(StringComparer.Ordinal);
            var manifestIds = new HashSet<string>(StringComparer.Ordinal);
            var reports = new List<Report>();
            foreach (var team in teams)
            {
                if (team == null || !ValidId(team.Id) || !ids.Add(team.Id))
                    throw new ArgumentException("Invalid or duplicate team ID.", nameof(teams));

                // A physical crate may change teams but cannot be on two pallets.
                var expected = Index(team.Expected, expectedIds, nameof(team.Expected));
                var manifest = Index(team.Manifest, manifestIds, nameof(team.Manifest));
                reports.Add(new Report(team.Id, expected, manifest));
            }
            reports.Sort((a, b) => string.CompareOrdinal(a.TeamId, b.TeamId));
            return (fit.Status, reports.AsReadOnly());
        }

        private static bool ValidId(string id) =>
            !string.IsNullOrWhiteSpace(id) && id == id.Trim();

        private static HashSet<string> Index(IReadOnlyList<string> crates,
            HashSet<string> seen, string field)
        {
            if (crates == null) throw new ArgumentNullException(field);
            var local = new HashSet<string>(StringComparer.Ordinal);
            foreach (string id in crates)
            {
                if (!ValidId(id) || !seen.Add(id))
                    throw new ArgumentException("Invalid or duplicate crate ID.", field);
                local.Add(id);
            }
            return local;
        }

        private static IReadOnlyList<string> Difference(HashSet<string> source, HashSet<string> other)
        {
            var result = new List<string>();
            foreach (string id in source)
                if (!other.Contains(id)) result.Add(id);
            result.Sort(StringComparer.Ordinal);
            return result.AsReadOnly();
        }
    }
}
