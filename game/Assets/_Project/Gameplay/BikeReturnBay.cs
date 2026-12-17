using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class BikeReturnBay
    {
        public enum Outcome { Unknown, Incompatible, InvalidInput, NoSolution, Success }

        public readonly struct BikeReturn
        {
            public readonly string Id;
            public readonly bool FaultReported;
            public readonly bool InspectionComplete;

            public BikeReturn(string id, bool faultReported, bool inspectionComplete)
            {
                Id = id;
                FaultReported = faultReported;
                InspectionComplete = inspectionComplete;
            }
        }

        public sealed class Group
        {
            public IReadOnlyList<string> Ids { get; }
            public int MissingPlaces { get; }

            internal Group(List<string> ids, int capacity)
            {
                ids.Sort(StringComparer.Ordinal);
                Ids = ids.AsReadOnly();
                MissingPlaces = Math.Max(0, checked(ids.Count - capacity));
            }
        }

        // Groups are available only for Success and NoSolution.
        public static (Outcome Status, Group Service, Group Inspection, Group Ready) Sort(
            CargoFit.Feature? declared, IReadOnlyList<BikeReturn> returns,
            int serviceCapacity, int inspectionCapacity, int readyCapacity)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status == CargoFit.Verdict.Unknown)
                return (Outcome.Unknown, null, null, null);
            if (fit.Status == CargoFit.Verdict.Incompatible)
                return (Outcome.Incompatible, null, null, null);

            if (returns == null || serviceCapacity < 0 || inspectionCapacity < 0 || readyCapacity < 0)
                return (Outcome.InvalidInput, null, null, null);

            var seen = new HashSet<string>(StringComparer.Ordinal);
            var serviceIds = new List<string>();
            var inspectionIds = new List<string>();
            var readyIds = new List<string>();
            foreach (var bike in returns)
            {
                if (string.IsNullOrWhiteSpace(bike.Id) || !seen.Add(bike.Id))
                    return (Outcome.InvalidInput, null, null, null);

                if (bike.FaultReported)
                    serviceIds.Add(bike.Id);
                else if (!bike.InspectionComplete)
                    inspectionIds.Add(bike.Id);
                else
                    readyIds.Add(bike.Id);
            }

            var service = new Group(serviceIds, serviceCapacity);
            var inspection = new Group(inspectionIds, inspectionCapacity);
            var ready = new Group(readyIds, readyCapacity);
            bool fits = service.MissingPlaces == 0 && inspection.MissingPlaces == 0 && ready.MissingPlaces == 0;
            return (fits ? Outcome.Success : Outcome.NoSolution, service, inspection, ready);
        }
    }
}
