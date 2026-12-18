using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class StageFreightScan
    {
        public readonly struct Entry
        {
            public readonly string CrateId;
            public readonly string CrewId;

            public Entry(string crateId, string crewId)
            {
                CrateId = crateId;
                CrewId = crewId;
            }

            internal bool Valid => !string.IsNullOrWhiteSpace(CrateId) &&
                                   !string.IsNullOrWhiteSpace(CrewId);
        }

        public enum Outcome { Unknown, Incompatible, InvalidData, Complete, Incomplete }
        public enum Decision { Accepted, ForeignCrate, WrongCrew, Duplicate }

        public sealed class Report
        {
            public Outcome Status { get; }
            // One decision per input scan, in the same order, for evaluated courses only.
            public IReadOnlyList<Decision> Decisions { get; }
            public IReadOnlyList<Entry> Missing { get; }

            internal Report(Outcome status, Decision[] decisions = null, Entry[] missing = null)
            {
                Status = status;
                Decisions = Array.AsReadOnly(decisions ?? Array.Empty<Decision>());
                Missing = Array.AsReadOnly(missing ?? Array.Empty<Entry>());
            }
        }

        public static Report Evaluate(CargoFit.Feature? declared, IReadOnlyList<Entry> manifest,
            IReadOnlyList<Entry> scans)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return new Report(fit.Status == CargoFit.Verdict.Incompatible
                    ? Outcome.Incompatible : Outcome.Unknown);

            if (manifest == null || manifest.Count <= 0 || scans == null || scans.Count < 0)
                return new Report(Outcome.InvalidData);

            var expected = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (var item in manifest)
                if (!item.Valid || !expected.TryAdd(item.CrateId, item.CrewId))
                    return new Report(Outcome.InvalidData);

            var closed = new HashSet<string>(StringComparer.Ordinal);
            var decisions = new Decision[scans.Count];
            for (int i = 0; i < decisions.Length; i++)
            {
                var scan = scans[i];
                if (!scan.Valid) return new Report(Outcome.InvalidData);

                if (!expected.TryGetValue(scan.CrateId, out var crew))
                    decisions[i] = Decision.ForeignCrate;
                else if (closed.Contains(scan.CrateId))
                    decisions[i] = Decision.Duplicate;
                else if (!string.Equals(crew, scan.CrewId, StringComparison.Ordinal))
                    decisions[i] = Decision.WrongCrew;
                else
                {
                    closed.Add(scan.CrateId);
                    decisions[i] = Decision.Accepted;
                }
            }

            var missing = new List<Entry>();
            foreach (var item in manifest)
                if (!closed.Contains(item.CrateId)) missing.Add(item);
            missing.Sort((a, b) => string.CompareOrdinal(a.CrateId, b.CrateId));
            return new Report(missing.Count == 0 ? Outcome.Complete : Outcome.Incomplete,
                decisions, missing.ToArray());
        }
    }
}
