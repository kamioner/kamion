using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class ChillCompartmentMatch
    {
        public enum Status { Unknown, Incompatible, InvalidInput, LimitReached, NoSolution, Matched }
        public enum Chamber { A, B }

        public readonly struct Compartment
        {
            public readonly int SetpointTenthsC;
            public readonly int CapacityKg;

            public Compartment(int setpointTenthsC, int capacityKg)
            {
                SetpointTenthsC = setpointTenthsC;
                CapacityKg = capacityKg;
            }

            private bool Accepts(Lot lot) =>
                lot.MinTenthsC <= SetpointTenthsC && SetpointTenthsC <= lot.MaxTenthsC;

            internal bool Fits(Lot lot, int remainingKg) => lot.Kg <= remainingKg && Accepts(lot);
        }

        public readonly struct Lot
        {
            public readonly int Kg;
            public readonly int MinTenthsC;
            public readonly int MaxTenthsC;

            public Lot(int kg, int minTenthsC, int maxTenthsC)
            {
                Kg = kg;
                MinTenthsC = minTenthsC;
                MaxTenthsC = maxTenthsC;
            }
        }

        public readonly struct Result
        {
            public readonly Status Outcome;
            public readonly long NodesVisited;
            // One entry per manifest position on success, empty otherwise.
            public readonly IReadOnlyList<Chamber> Assignment;

            internal Result(Status outcome, long nodes = 0, Chamber[] assignment = null)
            {
                Outcome = outcome;
                NodesVisited = nodes;
                Assignment = assignment == null ? Array.Empty<Chamber>() : Array.AsReadOnly(assignment);
            }
        }

        // DFS in manifest order, A before B. Count the root and every feasible prefix.
        public static Result Match(CargoFit.Feature? declared, Compartment a, Compartment b,
            IReadOnlyList<Lot> lots, long nodeLimit)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Refrigeration, declared);
            if (fit.Status == CargoFit.Verdict.Incompatible) return new Result(Status.Incompatible);
            if (fit.Status != CargoFit.Verdict.Compatible) return new Result(Status.Unknown);

            if (lots == null || nodeLimit < 0 || a.CapacityKg < 0 || b.CapacityKg < 0)
                return new Result(Status.InvalidInput);
            foreach (var lot in lots)
                if (lot.Kg <= 0 || lot.MinTenthsC > lot.MaxTenthsC)
                    return new Result(Status.InvalidInput);

            if (nodeLimit == 0) return new Result(Status.LimitReached);
            long nodes = 1;
            var path = new Chamber[lots.Count];
            int freeA = a.CapacityKg, freeB = b.CapacityKg;
            int depth = 0;
            bool tryA = true;
            while (depth < lots.Count)
            {
                var lot = lots[depth];
                bool useA = tryA && a.Fits(lot, freeA);
                if (!useA && !b.Fits(lot, freeB))
                {
                    // Skip exhausted B branches, then undo A to try its sibling.
                    while (depth > 0 && path[depth - 1] == Chamber.B)
                        freeB += lots[--depth].Kg;
                    if (depth == 0) return new Result(Status.NoSolution, nodes);
                    freeA += lots[--depth].Kg;
                    tryA = false;
                    continue;
                }

                if (nodes == nodeLimit) return new Result(Status.LimitReached, nodes);
                nodes++;
                path[depth++] = useA ? Chamber.A : Chamber.B;
                if (useA) freeA -= lot.Kg;
                else freeB -= lot.Kg;
                tryA = true;
            }
            return new Result(Status.Matched, nodes, path);
        }
    }
}
