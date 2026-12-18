using System;

namespace Game.Gameplay
{
    public static class OrchestraEncore
    {
        public readonly struct Ending
        {
            public readonly string Id;
            public readonly long EndMinute;

            public Ending(string id, long endMinute)
            {
                Id = id;
                EndMinute = endMinute;
            }
        }

        public readonly struct Plan
        {
            public readonly Ending Concert;
            public readonly long PickupMinute;
            public readonly long LoadedMinute;
            public readonly long WaitMinutes;
            public readonly long ReserveMinutes;
            public bool Fits => ReserveMinutes >= 0;

            internal Plan(Ending end, long packing, long arrival, long loading, long closing)
            {
                Concert = end;
                PickupMinute = Math.Max(checked(end.EndMinute + packing), arrival);
                LoadedMinute = checked(PickupMinute + loading);
                WaitMinutes = PickupMinute - arrival;
                ReserveMinutes = closing - LoadedMinute;
            }
        }

        public readonly struct Comparison
        {
            public readonly Plan Earlier;
            public readonly Plan Later;
            public long ExtraWaitMinutes => Later.WaitMinutes - Earlier.WaitMinutes;

            internal Comparison(Plan earlier, Plan later)
            {
                Earlier = earlier;
                Later = later;
            }
        }

        // Continuous simulation minutes. Equal endings are ordered by ordinal ID.
        public static (CargoFit.Verdict Status, Comparison? Plans) Compare(
            CargoFit.Feature? declared, Ending first, Ending second, long packingMinutes,
            long arrivalMinute, long loadingMinutes, long closingMinute)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (status != CargoFit.Verdict.Compatible)
                return (status, null);

            Validate(first, nameof(first));
            Validate(second, nameof(second));
            int order = string.CompareOrdinal(first.Id, second.Id);
            if (order == 0)
                throw new ArgumentException("Duplicate ending ID.", nameof(second));
            if (packingMinutes < 0) throw new ArgumentOutOfRangeException(nameof(packingMinutes));
            if (arrivalMinute < 0) throw new ArgumentOutOfRangeException(nameof(arrivalMinute));
            if (loadingMinutes < 0) throw new ArgumentOutOfRangeException(nameof(loadingMinutes));
            if (closingMinute < 0) throw new ArgumentOutOfRangeException(nameof(closingMinute));

            if (first.EndMinute > second.EndMinute ||
                (first.EndMinute == second.EndMinute && order > 0))
                (first, second) = (second, first);

            Plan Build(Ending end) =>
                new Plan(end, packingMinutes, arrivalMinute, loadingMinutes, closingMinute);

            return (status, new Comparison(Build(first), Build(second)));
        }

        private static void Validate(Ending end, string parameter)
        {
            if (string.IsNullOrWhiteSpace(end.Id))
                throw new ArgumentException("Missing ending ID.", parameter);
            if (end.EndMinute < 0)
                throw new ArgumentOutOfRangeException(parameter);
        }
    }
}
