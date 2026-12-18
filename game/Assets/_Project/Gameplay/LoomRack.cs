using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class LoomRack
    {
        public readonly struct Piece
        {
            public readonly string Id;
            public readonly int LengthMm;

            public Piece(string id, int lengthMm)
            {
                Id = id;
                LengthMm = lengthMm;
            }
        }

        public sealed class Plan
        {
            public IReadOnlyList<(string ShaftId, string SupportId)> Assignments { get; }
            public IReadOnlyList<string> Unshipped { get; }
            public bool Complete => Unshipped.Count == 0;

            internal Plan(List<(string, string)> assignments, List<string> unshipped)
            {
                Assignments = assignments.AsReadOnly();
                Unshipped = unshipped.AsReadOnly();
            }
        }

        public static (CargoFit.Verdict Status, Plan Result) Assign(CargoFit.Feature? declared,
            IReadOnlyList<Piece> shafts, IReadOnlyList<Piece> supports)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (status != CargoFit.Verdict.Compatible) return (status, null);

            var ordered = ValidateAndSort(shafts, nameof(shafts));
            var rack = ValidateAndSort(supports, nameof(supports));
            var free = new SortedSet<Piece>(Comparer<Piece>.Create((a, b) =>
            {
                int length = a.LengthMm.CompareTo(b.LengthMm);
                return length != 0 ? length : string.CompareOrdinal(a.Id, b.Id);
            }));
            var assignments = new List<(string, string)>();
            var unshipped = new List<string>();
            int next = 0;
            foreach (var shaft in ordered)
            {
                // Shorter shafts keep all previously eligible supports in play.
                while (next < rack.Count && rack[next].LengthMm >= shaft.LengthMm)
                    free.Add(rack[next++]);

                if (free.Count == 0)
                {
                    unshipped.Add(shaft.Id);
                    continue;
                }

                var best = free.Min;
                free.Remove(best);
                assignments.Add((shaft.Id, best.Id));
            }
            return (status, new Plan(assignments, unshipped));
        }

        private static List<Piece> ValidateAndSort(IReadOnlyList<Piece> pieces, string parameter)
        {
            if (pieces == null) throw new ArgumentNullException(parameter);
            var ids = new HashSet<string>(StringComparer.Ordinal);
            var copy = new List<Piece>();
            foreach (var piece in pieces)
            {
                if (string.IsNullOrWhiteSpace(piece.Id) || !ids.Add(piece.Id))
                    throw new ArgumentException("Expected a nonblank, unique ID.", parameter);
                if (piece.LengthMm <= 0)
                    throw new ArgumentOutOfRangeException(parameter, "Length must be positive.");
                copy.Add(piece);
            }
            copy.Sort((a, b) =>
            {
                int length = b.LengthMm.CompareTo(a.LengthMm);
                return length != 0 ? length : string.CompareOrdinal(a.Id, b.Id);
            });
            return copy;
        }
    }
}
