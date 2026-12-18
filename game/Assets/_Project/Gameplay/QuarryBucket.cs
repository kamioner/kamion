namespace Game.Gameplay
{
    public static class QuarryBucket
    {
        public enum Status { InvalidInput, Unknown, Incompatible, NoSolution, Success }

        // Loading occupies [startMinute, endMinute) within the supplied window.
        public static (Status Outcome, long FullBuckets, long PartialKg, long Cycles,
            long DurationMinutes, long EndMinute) Calculate(
            CargoFit.Feature? declared, long requestedKg, long bucketKg,
            long setupMinutes, long cycleMinutes, long startMinute, long untilMinute)
        {
            if (requestedKg <= 0 || bucketKg <= 0 || setupMinutes < 0 ||
                cycleMinutes <= 0 || startMinute < 0 || untilMinute <= startMinute)
                return (Status.InvalidInput, 0, 0, 0, 0, 0);

            var fit = CargoFit.Check(CargoFit.Feature.LooseBulk, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (fit.Status == CargoFit.Verdict.Unknown ? Status.Unknown : Status.Incompatible,
                    0, 0, 0, 0, 0);

            long full = requestedKg / bucketKg;
            long partialKg = requestedKg % bucketKg;
            long cycles = full + (partialKg == 0 ? 0 : 1);
            // Bound the complete duration before multiplying or adding to the epoch.
            if (cycles > (long.MaxValue - startMinute - setupMinutes) / cycleMinutes)
                return (Status.InvalidInput, 0, 0, 0, 0, 0);

            long duration = setupMinutes + cycles * cycleMinutes;
            long end = startMinute + duration;
            if (end > untilMinute)
                return (Status.NoSolution, 0, 0, 0, 0, 0);

            return (Status.Success, full, partialKg, cycles, duration, end);
        }
    }
}
