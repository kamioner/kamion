using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class RailUnload
    {
        public enum Status { InvalidInput, Unknown, Incompatible, NotInTrain, Ready }

        public readonly struct Trailer
        {
            public readonly string Id;
            public readonly int OperatorOrder;
            public readonly long UnloadMinutes;

            public Trailer(string id, int operatorOrder, long unloadMinutes)
            {
                Id = id;
                OperatorOrder = operatorOrder;
                UnloadMinutes = unloadMinutes;
            }
        }

        // ReadyMinute is the exclusive end of the target's unloading interval.
        public static (Status Status, long? ReadyMinute) Calculate(
            long arrivalMinute, long preparationMinutes, IReadOnlyList<Trailer> train,
            string targetId, CargoFit.Feature? declared)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status == CargoFit.Verdict.Unknown) return (Status.Unknown, null);
            if (fit.Status != CargoFit.Verdict.Compatible) return (Status.Incompatible, null);

            if (arrivalMinute < 0 || preparationMinutes < 0 || train == null ||
                train.Count == 0 || string.IsNullOrWhiteSpace(targetId))
                return (Status.InvalidInput, null);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            int? targetOrder = null;
            foreach (var trailer in train)
            {
                if (string.IsNullOrWhiteSpace(trailer.Id) || !ids.Add(trailer.Id) ||
                    trailer.OperatorOrder < 0 || trailer.UnloadMinutes <= 0)
                    return (Status.InvalidInput, null);

                if (trailer.Id == targetId) targetOrder = trailer.OperatorOrder;
            }
            if (!targetOrder.HasValue) return (Status.NotInTrain, null);

            // Sum the operator's prefix without sorting or changing the manifest.
            if (preparationMinutes > long.MaxValue - arrivalMinute)
                return (Status.InvalidInput, null);
            long minute = arrivalMinute + preparationMinutes;
            foreach (var trailer in train)
            {
                if (trailer.OperatorOrder > targetOrder.Value ||
                    (trailer.OperatorOrder == targetOrder.Value &&
                     string.CompareOrdinal(trailer.Id, targetId) > 0))
                    continue;

                if (trailer.UnloadMinutes > long.MaxValue - minute)
                    return (Status.InvalidInput, null);
                minute += trailer.UnloadMinutes;
            }
            return (Status.Ready, minute);
        }
    }
}
