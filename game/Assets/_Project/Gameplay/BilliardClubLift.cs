using System;

namespace Game.Gameplay
{
    // One palletised crate per trip. Dimensions include the packaging and pallet.
    public static class BilliardClubLift
    {
        public readonly struct Crate
        {
            public readonly string Id;
            public readonly int WidthMm, DepthMm, HeightMm;
            public readonly long MassG;

            public Crate(string id, int widthMm, int depthMm, int heightMm, long massG)
            {
                Id = id;
                WidthMm = widthMm;
                DepthMm = depthMm;
                HeightMm = heightMm;
                MassG = massG;
            }
        }

        public readonly struct Lift
        {
            public readonly string Id;
            public readonly int DoorWidthMm, DoorHeightMm;
            public readonly int CabinWidthMm, CabinDepthMm, CabinHeightMm;
            public readonly long CapacityG;

            public Lift(string id, int doorWidthMm, int doorHeightMm,
                int cabinWidthMm, int cabinDepthMm, int cabinHeightMm, long capacityG)
            {
                Id = id;
                DoorWidthMm = doorWidthMm;
                DoorHeightMm = doorHeightMm;
                CabinWidthMm = cabinWidthMm;
                CabinDepthMm = cabinDepthMm;
                CabinHeightMm = cabinHeightMm;
                CapacityG = capacityG;
            }
        }

        [Flags]
        public enum Refusal
        {
            None = 0,
            DoorWidth = 1,
            DoorHeight = 2,
            CabinWidth = 4,
            CabinDepth = 8,
            CabinHeight = 16,
            Overload = 32
        }

        public readonly struct Result
        {
            public readonly CargoFit.Verdict Verdict;
            // Null means skipped. None means this orientation is feasible.
            public readonly Refusal? Straight, Turned90;
            public bool CanEnter => Straight == Refusal.None || Turned90 == Refusal.None;

            internal Result(CargoFit.Verdict verdict, Refusal? straight, Refusal? turned90)
            {
                Verdict = verdict;
                Straight = straight;
                Turned90 = turned90;
            }
        }

        public static Result Check(Crate crate, Lift lift, CargoFit.Feature? declared)
        {
            var verdict = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (verdict != CargoFit.Verdict.Compatible)
                return new Result(verdict, null, null);

            if (string.IsNullOrWhiteSpace(crate.Id))
                throw new ArgumentException("Missing crate ID.", nameof(crate));
            if (string.IsNullOrWhiteSpace(lift.Id))
                throw new ArgumentException("Missing lift ID.", nameof(lift));
            if (crate.WidthMm <= 0 || crate.DepthMm <= 0 || crate.HeightMm <= 0 || crate.MassG <= 0)
                throw new ArgumentOutOfRangeException(nameof(crate));
            if (lift.DoorWidthMm <= 0 || lift.DoorHeightMm <= 0 || lift.CabinWidthMm <= 0 ||
                lift.CabinDepthMm <= 0 || lift.CabinHeightMm <= 0 || lift.CapacityG <= 0)
                throw new ArgumentOutOfRangeException(nameof(lift));

            var common = Refusal.None;
            if (crate.MassG > lift.CapacityG) common |= Refusal.Overload;
            if (crate.HeightMm > lift.DoorHeightMm) common |= Refusal.DoorHeight;
            if (crate.HeightMm > lift.CabinHeightMm) common |= Refusal.CabinHeight;

            // Rotation happens outside. Keep the same width through the door and inside.
            Refusal Evaluate(int width, int depth)
            {
                var reasons = common;
                if (width > lift.DoorWidthMm) reasons |= Refusal.DoorWidth;
                if (width > lift.CabinWidthMm) reasons |= Refusal.CabinWidth;
                if (depth > lift.CabinDepthMm) reasons |= Refusal.CabinDepth;
                return reasons;
            }

            return new Result(verdict, Evaluate(crate.WidthMm, crate.DepthMm),
                Evaluate(crate.DepthMm, crate.WidthMm));
        }
    }
}
