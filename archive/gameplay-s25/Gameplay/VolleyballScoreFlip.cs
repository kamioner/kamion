using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Gameplay
{
    public static class VolleyballScoreFlip
    {
        public readonly struct Hall
        {
            public readonly string Id;
            public readonly long MinimumMm;

            public Hall(string id, long minimumMm)
            {
                Id = id;
                MinimumMm = minimumMm;
            }
        }

        public readonly struct Board
        {
            public readonly string Id;
            public readonly long DigitMm;
            public readonly bool IsFree;

            public Board(string id, long digitMm, bool isFree)
            {
                Id = id;
                DigitMm = digitMm;
                IsFree = isFree;
            }
        }

        public enum Outcome { Blocked, InvalidData, Assigned, Infeasible }

        public sealed class Plan
        {
            public IReadOnlyList<(string HallId, string BoardId)> Assignments { get; }
            public IReadOnlyList<string> Unassigned { get; }

            internal Plan(List<(string, string)> assignments, List<string> unassigned)
            {
                Assignments = assignments.AsReadOnly();
                Unassigned = unassigned.AsReadOnly();
            }
        }

        public static (CargoFit.Verdict Verdict, Outcome Status, Plan Result) Assign(
            CargoFit.Feature? declared, IReadOnlyList<Hall> halls, IReadOnlyList<Board> boards)
        {
            var verdict = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (verdict != CargoFit.Verdict.Compatible)
                return (verdict, Outcome.Blocked, null);

            if (halls == null || boards == null)
                return (verdict, Outcome.InvalidData, null);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var hall in halls)
                if (string.IsNullOrWhiteSpace(hall.Id) || hall.MinimumMm <= 0 || !ids.Add(hall.Id))
                    return (verdict, Outcome.InvalidData, null);

            ids.Clear();
            foreach (var board in boards)
                if (string.IsNullOrWhiteSpace(board.Id) || board.DigitMm <= 0 || !ids.Add(board.Id))
                    return (verdict, Outcome.InvalidData, null);

            var free = boards.Where(b => b.IsFree).OrderBy(b => b.DigitMm)
                .ThenBy(b => b.Id, StringComparer.Ordinal).ToArray();
            var pairs = new List<(string, string)>();
            var missing = new List<string>();
            int next = 0;
            foreach (var hall in halls.OrderBy(h => h.MinimumMm).ThenBy(h => h.Id, StringComparer.Ordinal))
            {
                // Later halls need at least as much height, so skipped boards cannot fit them.
                while (next < free.Length && free[next].DigitMm < hall.MinimumMm)
                    next++;

                if (next == free.Length)
                    missing.Add(hall.Id);
                else
                    pairs.Add((hall.Id, free[next++].Id));
            }

            return (verdict, missing.Count == 0 ? Outcome.Assigned : Outcome.Infeasible,
                new Plan(pairs, missing));
        }
    }
}
