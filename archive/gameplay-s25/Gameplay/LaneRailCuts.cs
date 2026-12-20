using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class LaneRailCuts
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

        public sealed class Result
        {
            public IReadOnlyList<(Piece Cut, string RailId)> Completed { get; }
            public IReadOnlyList<Piece> Unfulfilled { get; }
            public IReadOnlyList<Piece> Available { get; }
            public long WasteMm { get; }

            internal Result(List<(Piece, string)> completed, List<Piece> unfulfilled,
                List<Piece> available, long wasteMm)
            {
                Completed = completed.AsReadOnly();
                Unfulfilled = unfulfilled.AsReadOnly();
                Available = available.AsReadOnly();
                WasteMm = wasteMm;
            }
        }

        // Rail and cut IDs are unique within their respective lists.
        public static (CargoFit.Verdict Status, Result Plan) PlanCuts(
            CargoFit.Feature? declared, IReadOnlyList<Piece> rails, IReadOnlyList<Piece> cuts,
            int kerfMm, int minReusableMm)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (fit.Status, null);

            if (kerfMm < 0) throw new ArgumentOutOfRangeException(nameof(kerfMm));
            if (minReusableMm <= 0) throw new ArgumentOutOfRangeException(nameof(minReusableMm));
            Validate(rails, nameof(rails));
            Validate(cuts, nameof(cuts));

            var pool = new List<Piece>(rails);
            var completed = new List<(Piece, string)>();
            var missed = new List<Piece>();
            long waste = 0;
            foreach (var cut in cuts)
            {
                int best = -1;
                for (int i = 0; i < pool.Count; i++)
                {
                    var rail = pool[i];
                    int spare = rail.LengthMm - cut.LengthMm;
                    if (spare != 0 && spare < kerfMm) continue;
                    if (best < 0 || rail.LengthMm < pool[best].LengthMm ||
                        (rail.LengthMm == pool[best].LengthMm &&
                         string.CompareOrdinal(rail.Id, pool[best].Id) < 0))
                        best = i;
                }

                if (best < 0)
                {
                    missed.Add(cut);
                    continue;
                }

                var source = pool[best];
                completed.Add((cut, source.Id));
                int excess = source.LengthMm - cut.LengthMm;
                int remainder = excess == 0 ? 0 : excess - kerfMm;
                if (remainder >= minReusableMm)
                {
                    pool[best] = new Piece(source.Id, remainder);
                    waste = checked(waste + kerfMm);
                }
                else
                {
                    pool.RemoveAt(best);
                    waste = checked(waste + excess);
                }
            }
            return (fit.Status, new Result(completed, missed, pool, waste));
        }

        private static void Validate(IReadOnlyList<Piece> pieces, string name)
        {
            if (pieces == null) throw new ArgumentNullException(name);
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var piece in pieces)
            {
                if (string.IsNullOrWhiteSpace(piece.Id) || !ids.Add(piece.Id))
                    throw new ArgumentException("Expected a nonblank, unique ID.", name);
                if (piece.LengthMm <= 0) throw new ArgumentOutOfRangeException(name);
            }
        }
    }
}
