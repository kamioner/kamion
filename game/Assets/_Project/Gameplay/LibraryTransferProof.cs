using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Gameplay
{
    public static class LibraryTransferProof
    {
        public enum Step { Issue, Load, Receive }
        public enum Outcome { Unknown, Incompatible, InvalidData, NoClosure, HasClosures }

        // PrefixLength counts accepted steps. FirstErrorIndex points into the original input.
        public readonly struct Proof
        {
            public readonly string Id;
            public readonly int PrefixLength;
            public readonly int? FirstErrorIndex;
            public bool Closed => !FirstErrorIndex.HasValue && PrefixLength == 3;

            internal Proof(string id, int length, int? error)
            {
                Id = id;
                PrefixLength = length;
                FirstErrorIndex = error;
            }
        }

        // One manifest row per physical copy. A copy without events has an empty prefix.
        public static (Outcome Status, IReadOnlyList<Proof> Proofs) Check(
            CargoFit.Feature? declared,
            IReadOnlyList<(string Id, string Source, string Destination)> manifest,
            IReadOnlyList<(string Id, Step Action, string Branch, long Minute)> events)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status == CargoFit.Verdict.Unknown)
                return (Outcome.Unknown, Array.Empty<Proof>());
            if (fit.Status == CargoFit.Verdict.Incompatible)
                return (Outcome.Incompatible, Array.Empty<Proof>());

            var invalid = (Outcome.InvalidData, Array.Empty<Proof>());
            if (manifest == null || events == null)
                return invalid;

            var histories = new Dictionary<string, List<int>>(StringComparer.Ordinal);
            foreach (var row in manifest)
            {
                if (string.IsNullOrWhiteSpace(row.Id) || string.IsNullOrWhiteSpace(row.Source) ||
                    string.IsNullOrWhiteSpace(row.Destination) || row.Source == row.Destination ||
                    !histories.TryAdd(row.Id, new List<int>()))
                    return invalid;
            }

            for (int i = 0; i < events.Count; i++)
            {
                var e = events[i];
                if (string.IsNullOrWhiteSpace(e.Id) || string.IsNullOrWhiteSpace(e.Branch) ||
                    e.Minute < 0 || (int)e.Action < 0 || (int)e.Action > (int)Step.Receive ||
                    !histories.TryGetValue(e.Id, out var history))
                    return invalid;
                history.Add(i);
            }

            var proofs = new List<Proof>();
            var status = Outcome.NoClosure;
            foreach (var row in manifest.OrderBy(x => x.Id, StringComparer.Ordinal))
            {
                int length = 0;
                int? error = null;
                // OrderBy is stable. Compare absolute minutes without subtracting them.
                foreach (int index in histories[row.Id].OrderBy(i => events[i].Minute))
                {
                    var e = events[index];
                    string branch = e.Action == Step.Receive ? row.Destination : row.Source;
                    if ((int)e.Action != length || e.Branch != branch)
                    {
                        error = index;
                        break;
                    }
                    length++;
                }

                var proof = new Proof(row.Id, length, error);
                proofs.Add(proof);
                if (proof.Closed) status = Outcome.HasClosures;
            }
            return (status, proofs);
        }
    }
}
