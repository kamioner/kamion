using System;

namespace Game.Gameplay
{
    public static class PipeEmptyStack
    {
        public enum Outcome { Blocked, InvalidData, TooLow, Loaded }

        // One definition per trip. FirstMm includes the pallet.
        public readonly struct Crate
        {
            public readonly string Id;
            public readonly int FirstMm, IncrementMm, StackLimit, PlacesPerStack;

            public Crate(string id, int firstMm, int incrementMm, int stackLimit, int placesPerStack)
            {
                Id = id;
                FirstMm = firstMm;
                IncrementMm = incrementMm;
                StackLimit = stackLimit;
                PlacesPerStack = placesPerStack;
            }
        }

        public readonly struct Load
        {
            public readonly int MaxPerStack, Stacks, LastStackCount, OccupiedPlaces;

            internal Load(int maxPerStack, int stacks, int lastStackCount, int occupiedPlaces)
            {
                MaxPerStack = maxPerStack;
                Stacks = stacks;
                LastStackCount = lastStackCount;
                OccupiedPlaces = occupiedPlaces;
            }
        }

        public static (CargoFit.Verdict Fit, Outcome Status, Load? Plan) Calculate(
            CargoFit.Feature? declared, Crate crate, int count, int vehicleHeightMm)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return (fit, Outcome.Blocked, null);

            if (string.IsNullOrWhiteSpace(crate.Id) || crate.Id.Trim() != crate.Id ||
                crate.FirstMm <= 0 || crate.IncrementMm <= 0 || crate.StackLimit <= 0 ||
                crate.PlacesPerStack <= 0 || count <= 0 || vehicleHeightMm <= 0)
                return (fit, Outcome.InvalidData, null);

            if (vehicleHeightMm < crate.FirstMm)
                return (fit, Outcome.TooLow, null);

            int capacity = Math.Min(crate.StackLimit,
                1 + (vehicleHeightMm - crate.FirstMm) / crate.IncrementMm);
            // Reserve one crate for the last stack so exact multiples end with a full stack.
            int stacks = 1 + (count - 1) / capacity;
            int last = 1 + (count - 1) % capacity;
            long places = (long)stacks * crate.PlacesPerStack;
            if (places > int.MaxValue)
                return (fit, Outcome.InvalidData, null);

            return (fit, Outcome.Loaded, new Load(capacity, stacks, last, (int)places));
        }
    }
}
