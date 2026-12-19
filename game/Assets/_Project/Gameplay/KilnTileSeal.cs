using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace Game.Gameplay
{
    public static class KilnTileSeal
    {
        public enum Operation { Apply, Replace, Receive }
        public enum Outcome { Valid, InvalidData, Infeasible }
        public enum Issue
        {
            None, InvalidManifest, InvalidEvent, InvalidMinute, ForeignCrate,
            AlreadyReceived, AlreadySealed, Unsealed, WrongSeal, ReusedSeal
        }

        public readonly struct Entry
        {
            public readonly long Minute;
            public readonly string CrateId;
            public readonly Operation Kind;
            public readonly string SealId;
            public readonly string OldSealId;

            // SealId is the new seal on Apply/Replace and the observed seal on Receive.
            public Entry(long minute, string crateId, Operation kind, string sealId, string oldSealId = null)
            {
                Minute = minute;
                CrateId = crateId;
                Kind = kind;
                SealId = sealId;
                OldSealId = oldSealId;
            }
        }

        public readonly struct Crate
        {
            // Null before application. Receipt retains the last verified seal for audit.
            public readonly string SealId;
            public readonly bool Received;

            internal Crate(string sealId, bool received)
            {
                SealId = sealId;
                Received = received;
            }
        }

        public sealed class Result
        {
            public readonly Outcome Status;
            public readonly Issue Problem;
            public readonly int? FailedEventIndex;
            public readonly IReadOnlyDictionary<string, Crate> Crates;

            internal Result(Outcome status, Issue problem, int? index, SortedDictionary<string, Crate> crates)
            {
                Status = status;
                Problem = problem;
                FailedEventIndex = index;
                Crates = new ReadOnlyDictionary<string, Crate>(crates);
            }
        }

        static bool ValidId(string id) => !string.IsNullOrWhiteSpace(id) && id == id.Trim();

        // Input order is authoritative, including within a minute. Output is ordinal by crate ID.
        public static (CargoFit.Verdict Fit, Result Report) Replay(CargoFit.Feature? declared,
            IReadOnlyList<string> crateIds, IReadOnlyList<Entry> events)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible) return (fit, null);

            var crates = new SortedDictionary<string, Crate>(StringComparer.Ordinal);
            if (crateIds == null || crateIds.Count <= 0)
                return (fit, new Result(Outcome.InvalidData, Issue.InvalidManifest, null, crates));

            foreach (string id in crateIds)
            {
                if (!ValidId(id) || crates.ContainsKey(id))
                {
                    crates.Clear();
                    return (fit, new Result(Outcome.InvalidData, Issue.InvalidManifest, null, crates));
                }
                crates.Add(id, default);
            }

            if (events == null || events.Count < 0)
                return (fit, new Result(Outcome.InvalidData, Issue.InvalidEvent, null, crates));

            var used = new HashSet<string>(StringComparer.Ordinal);
            long previous = 0;
            for (int i = 0; i < events.Count; i++)
            {
                Entry e = events[i];
                if (e.Minute < previous)
                    return (fit, new Result(Outcome.InvalidData, Issue.InvalidMinute, i, crates));
                if (!ValidId(e.CrateId) || !ValidId(e.SealId) ||
                    e.Kind < Operation.Apply || e.Kind > Operation.Receive ||
                    (e.Kind == Operation.Replace ? !ValidId(e.OldSealId) : e.OldSealId != null))
                    return (fit, new Result(Outcome.InvalidData, Issue.InvalidEvent, i, crates));

                Issue issue = Check(e, crates, used);
                if (issue != Issue.None)
                    return (fit, new Result(Outcome.Infeasible, issue, i, crates));

                used.Add(e.SealId);
                crates[e.CrateId] = new Crate(e.SealId, e.Kind == Operation.Receive);
                previous = e.Minute;
            }
            return (fit, new Result(Outcome.Valid, Issue.None, null, crates));
        }

        static Issue Check(Entry e, SortedDictionary<string, Crate> crates, HashSet<string> used)
        {
            if (!crates.TryGetValue(e.CrateId, out Crate crate)) return Issue.ForeignCrate;
            if (crate.Received) return Issue.AlreadyReceived;
            if (e.Kind == Operation.Apply)
            {
                if (crate.SealId != null) return Issue.AlreadySealed;
            }
            else
            {
                if (crate.SealId == null) return Issue.Unsealed;
                string expected = e.Kind == Operation.Replace ? e.OldSealId : e.SealId;
                if (expected != crate.SealId) return Issue.WrongSeal;
            }
            return e.Kind != Operation.Receive && used.Contains(e.SealId) ? Issue.ReusedSeal : Issue.None;
        }
    }
}
