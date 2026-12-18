using System;

namespace Game.Gameplay
{
    public static class KayakSeats
    {
        public readonly struct Plan
        {
            public readonly int Singles;
            public readonly int Doubles;

            internal Plan(int singles, int doubles)
            {
                Singles = singles;
                Doubles = doubles;
            }
        }

        public readonly struct Result
        {
            public readonly CargoFit.Verdict Verdict;
            public readonly Plan? Selection;
            public readonly int MissingSeats;

            internal Result(CargoFit.Verdict verdict, Plan? selection, int missingSeats)
            {
                Verdict = verdict;
                Selection = selection;
                MissingSeats = missingSeats;
            }
        }

        // A trip needs a positive group size. Stock counts may be zero.
        public static Result Choose(int people, int singles, int doubles, CargoFit.Feature? declared)
        {
            var verdict = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (verdict != CargoFit.Verdict.Compatible)
                return new Result(verdict, null, 0);

            if (people <= 0) throw new ArgumentOutOfRangeException(nameof(people));
            if (singles < 0) throw new ArgumentOutOfRangeException(nameof(singles));
            if (doubles < 0) throw new ArgumentOutOfRangeException(nameof(doubles));

            // Each full double saves one hull. Prefer a single for the last odd seat.
            int pairs = Math.Min(people / 2, doubles);
            int remaining = people - 2 * pairs;
            if (remaining <= singles)
                return new Result(verdict, new Plan(remaining, pairs), 0);

            // A spare double implies all pairs fit and exactly one person remains.
            if (pairs < doubles)
                return new Result(verdict, new Plan(0, pairs + 1), 0);

            return new Result(verdict, null, remaining - singles);
        }
    }
}
