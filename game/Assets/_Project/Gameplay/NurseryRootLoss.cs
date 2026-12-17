using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class NurseryRootLoss
    {
        public enum Status { Unknown, Incompatible, InvalidInput, NoSolution, Success }

        // A shipment lists each seedling once. Repeated observations describe the same defect.
        public static (Status Status, int Rejected, int Both, int Accepted) Evaluate(
            CargoFit.Feature? declared, IReadOnlyList<string> seedlings,
            IReadOnlyList<string> damaged, IReadOnlyList<string> dried)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status == CargoFit.Verdict.Unknown)
                return (Status.Unknown, 0, 0, 0);
            if (fit.Status == CargoFit.Verdict.Incompatible)
                return (Status.Incompatible, 0, 0, 0);
            if (seedlings == null || damaged == null || dried == null)
                return (Status.InvalidInput, 0, 0, 0);

            var shipment = new HashSet<string>(StringComparer.Ordinal);
            foreach (string id in seedlings)
                if (string.IsNullOrWhiteSpace(id) || !shipment.Add(id))
                    return (Status.InvalidInput, 0, 0, 0);

            var rejected = new HashSet<string>(damaged, StringComparer.Ordinal);
            var dry = new HashSet<string>(dried, StringComparer.Ordinal);
            if (!rejected.IsSubsetOf(shipment) || !dry.IsSubsetOf(shipment))
                return (Status.InvalidInput, 0, 0, 0);
            if (shipment.Count == 0)
                return (Status.NoSolution, 0, 0, 0);

            // Both counts are bounded by shipment.Count, even for complete overlap.
            int both = 0;
            checked
            {
                foreach (string id in dry)
                    if (!rejected.Add(id)) both++;
                return (Status.Success, rejected.Count, both, shipment.Count - rejected.Count);
            }
        }
    }
}
