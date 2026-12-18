using System;

namespace Game.Gameplay
{
    public static class ApiaryJarRun
    {
        public enum Status { Unknown, Incompatible, InvalidData, NoSolution, Completed }

        [Flags]
        public enum Blocker { None = 0, Glass = 1, Honey = 2, Labels = 4, Lids = 8 }

        // Remainders and blockers are available for Completed and NoSolution.
        public readonly struct Result
        {
            public readonly Status State;
            public readonly long FullJars, HoneyGramsLeft, GlassLeft, LidsLeft, LabelsLeft;
            public readonly Blocker Blockers;

            internal Result(Status state, long fullJars = 0, long honeyGramsLeft = 0,
                long glassLeft = 0, long lidsLeft = 0, long labelsLeft = 0,
                Blocker blockers = Blocker.None)
            {
                State = state;
                FullJars = fullJars;
                HoneyGramsLeft = honeyGramsLeft;
                GlassLeft = glassLeft;
                LidsLeft = lidsLeft;
                LabelsLeft = labelsLeft;
                Blockers = blockers;
            }
        }

        public static Result Calculate(CargoFit.Feature? declared, long honeyGrams,
            long gramsPerJar, long glass, long lids, long labels)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status == CargoFit.Verdict.Unknown) return new Result(Status.Unknown);
            if (fit.Status != CargoFit.Verdict.Compatible) return new Result(Status.Incompatible);

            if (honeyGrams < 0 || gramsPerJar <= 0 || glass < 0 || lids < 0 || labels < 0)
                return new Result(Status.InvalidData);

            long portions = honeyGrams / gramsPerJar;
            long count = Math.Min(Math.Min(portions, glass), Math.Min(lids, labels));
            var blockers = Blocker.None;
            if (count == portions) blockers |= Blocker.Honey;
            if (count == glass) blockers |= Blocker.Glass;
            if (count == lids) blockers |= Blocker.Lids;
            if (count == labels) blockers |= Blocker.Labels;

            // count <= portions, so the product cannot exceed the available mass.
            return new Result(count == 0 ? Status.NoSolution : Status.Completed,
                count, checked(honeyGrams - count * gramsPerJar),
                glass - count, lids - count, labels - count, blockers);
        }
    }
}
