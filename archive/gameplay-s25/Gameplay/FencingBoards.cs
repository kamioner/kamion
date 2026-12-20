using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class FencingBoards
    {
        public readonly struct Opening
        {
            public readonly string Id;
            public readonly int FromMm, ToMm;

            public Opening(string id, int fromMm, int toMm)
            {
                Id = id;
                FromMm = fromMm;
                ToMm = toMm;
            }
        }

        public readonly struct Side
        {
            public readonly string Id;
            public readonly int LengthMm;
            public readonly IReadOnlyList<Opening> Openings;

            public Side(string id, int lengthMm, params Opening[] openings)
            {
                Id = id;
                LengthMm = lengthMm;
                Openings = openings;
            }
        }

        public enum Status { InvalidData, NoSolution, Fits }

        public readonly struct Result
        {
            public readonly Status State;
            public readonly long? BoardCount;
            public readonly (string SideId, int FromMm, int ToMm)? FirstBadSegment;

            internal Result(Status state, long? count = null,
                (string, int, int)? badSegment = null)
            {
                State = state;
                BoardCount = count;
                FirstBadSegment = badSegment;
            }
        }

        // Kolejność boków z danych, na każdym boku od 0 do LengthMm.
        public static (CargoFit.Verdict Cargo, Result? Layout) Check(
            CargoFit.Feature? declared, int boardMm, IReadOnlyList<Side> sides)
        {
            var cargo = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (cargo.Status != CargoFit.Verdict.Compatible)
                return (cargo.Status, null);

            return (cargo.Status, Calculate(boardMm, sides));
        }

        private static Result Calculate(int boardMm, IReadOnlyList<Side> sides)
        {
            var invalid = new Result(Status.InvalidData);
            if (boardMm <= 0 || sides == null || sides.Count == 0)
                return invalid;

            var sideIds = new HashSet<string>(StringComparer.Ordinal);
            var openingIds = new HashSet<string>(StringComparer.Ordinal);
            (string, int, int)? firstBad = null;
            // Maksimum to int.MaxValue boków po int.MaxValue sztuk.
            long total = 0;
            foreach (var side in sides)
            {
                if (string.IsNullOrWhiteSpace(side.Id) || !sideIds.Add(side.Id) ||
                    side.LengthMm <= 0 || side.Openings == null)
                    return invalid;

                var openings = new List<Opening>(side.Openings);
                openings.Sort((a, b) => a.FromMm != b.FromMm
                    ? a.FromMm.CompareTo(b.FromMm)
                    : string.CompareOrdinal(a.Id, b.Id));

                int start = 0;
                foreach (var gate in openings)
                {
                    if (string.IsNullOrWhiteSpace(gate.Id) || !openingIds.Add(gate.Id) ||
                        gate.FromMm < start || gate.ToMm <= gate.FromMm || gate.ToMm > side.LengthMm)
                        return invalid;

                    CountSegment(gate.FromMm);
                    start = gate.ToMm;
                }
                CountSegment(side.LengthMm);

                // Po wadliwym odcinku nadal sprawdzamy poprawność pozostałych danych.
                void CountSegment(int end)
                {
                    int length = end - start;
                    if (length % boardMm != 0)
                        firstBad ??= (side.Id, start, end);
                    total += length / boardMm;
                }
            }

            return firstBad.HasValue
                ? new Result(Status.NoSolution, badSegment: firstBad)
                : new Result(Status.Fits, total);
        }
    }
}
