namespace Game.Gameplay
{
    public static class QuarryRemainder
    {
        public enum Status { InvalidInput, Unknown, Incompatible, NoSolution, Complete }

        // NoSolution retains the feasible part of the order. Rejected inputs have no plan.
        // Both timestamps count simulation minutes from the same epoch.
        public static (Status State, long Trips, long LastLoadKg, long OverdueKg) Plan(
            long remainingKg, long capacityKg, long firstDeliveryMinute,
            long intervalMinutes, long deadlineMinute, CargoFit.Feature? declared)
        {
            if (remainingKg < 0 || capacityKg <= 0 || firstDeliveryMinute < 0 ||
                intervalMinutes <= 0 || deadlineMinute < 0)
                return (Status.InvalidInput, 0, 0, 0);

            var fit = CargoFit.Check(CargoFit.Feature.LooseBulk, declared);
            if (fit.Status == CargoFit.Verdict.Unknown)
                return (Status.Unknown, 0, 0, 0);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (Status.Incompatible, 0, 0, 0);

            if (remainingKg == 0)
                return (Status.Complete, 0, 0, 0);
            if (firstDeliveryMinute > deadlineMinute)
                return (Status.NoSolution, 0, 0, remainingKg);

            // Compare zero-based trip indices so even an inclusive MaxValue deadline fits.
            long lastNeeded = (remainingKg - 1) / capacityKg;
            long lastAllowed = (deadlineMinute - firstDeliveryMinute) / intervalMinutes;
            if (lastAllowed >= lastNeeded)
                return (Status.Complete, lastNeeded + 1, remainingKg - lastNeeded * capacityKg, 0);

            // Fewer trips than needed implies their total capacity is below remainingKg.
            long trips = lastAllowed + 1;
            return (Status.NoSolution, trips, capacityKg, remainingKg - trips * capacityKg);
        }
    }
}
