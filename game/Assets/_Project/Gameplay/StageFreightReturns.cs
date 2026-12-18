using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class StageFreightReturns
    {
        public enum Condition { Serviceable, Damaged }
        public enum Outcome { Unknown, Incompatible, InvalidData, Reconciled }

        public readonly struct Crate
        {
            public readonly string Id, OwnerId, ModelId;

            public Crate(string id, string ownerId, string modelId)
            {
                Id = id;
                OwnerId = ownerId;
                ModelId = modelId;
            }
        }

        public readonly struct Scan
        {
            public readonly string Id;
            public readonly Condition State;

            public Scan(string id, Condition state)
            {
                Id = id;
                State = state;
            }
        }

        public sealed class Report
        {
            public Outcome Status { get; }
            public IReadOnlyList<Crate> Serviceable { get; }
            public IReadOnlyList<Crate> Damaged { get; }
            public IReadOnlyList<Crate> Missing { get; }
            public IReadOnlyList<string> UnknownIds { get; }

            internal Report(Outcome status)
            {
                Status = status;
                Serviceable = Damaged = Missing = Array.Empty<Crate>();
                UnknownIds = Array.Empty<string>();
            }

            internal Report(List<Crate> serviceable, List<Crate> damaged,
                List<Crate> missing, List<string> unknownIds)
            {
                Status = Outcome.Reconciled;
                Serviceable = serviceable.AsReadOnly();
                Damaged = damaged.AsReadOnly();
                Missing = missing.AsReadOnly();
                UnknownIds = unknownIds.AsReadOnly();
            }
        }

        // A missing crate or an unlisted scan is a finding, not a malformed manifest.
        public static Report Reconcile(CargoFit.Feature? declared,
            IReadOnlyList<Crate> manifest, IReadOnlyList<Scan> scans)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return new Report(fit.Status == CargoFit.Verdict.Incompatible
                    ? Outcome.Incompatible : Outcome.Unknown);

            if (manifest == null || scans == null)
                return new Report(Outcome.InvalidData);

            var crates = new SortedDictionary<string, Crate>(StringComparer.Ordinal);
            foreach (var crate in manifest)
            {
                if (string.IsNullOrWhiteSpace(crate.Id) || string.IsNullOrWhiteSpace(crate.OwnerId)
                    || string.IsNullOrWhiteSpace(crate.ModelId) || crates.ContainsKey(crate.Id))
                    return new Report(Outcome.InvalidData);
                crates.Add(crate.Id, crate);
            }

            var states = new SortedDictionary<string, Condition>(StringComparer.Ordinal);
            foreach (var scan in scans)
            {
                if (string.IsNullOrWhiteSpace(scan.Id)
                    || (scan.State != Condition.Serviceable && scan.State != Condition.Damaged)
                    || (states.TryGetValue(scan.Id, out var previous) && previous != scan.State))
                    return new Report(Outcome.InvalidData);
                states[scan.Id] = scan.State;
            }

            var serviceable = new List<Crate>();
            var damaged = new List<Crate>();
            var missing = new List<Crate>();
            foreach (var crate in crates.Values)
            {
                if (!states.TryGetValue(crate.Id, out var state))
                    missing.Add(crate);
                else if (state == Condition.Damaged)
                    damaged.Add(crate);
                else
                    serviceable.Add(crate);
            }

            var unknown = new List<string>();
            foreach (var id in states.Keys)
                if (!crates.ContainsKey(id)) unknown.Add(id);

            return new Report(serviceable, damaged, missing, unknown);
        }
    }
}
