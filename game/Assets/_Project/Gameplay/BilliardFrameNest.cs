using System;

namespace Game.Gameplay
{
    public static class BilliardFrameNest
    {
        public readonly struct Batch
        {
            public readonly string Id;
            public readonly int Count, FirstHeightMm, IncrementMm;

            public Batch(string id, int count, int firstHeightMm, int incrementMm)
            {
                Id = id;
                Count = count;
                FirstHeightMm = firstHeightMm;
                IncrementMm = incrementMm;
            }
        }

        public readonly struct Crate
        {
            public readonly int HeightMm, BottomMm, LidMm;

            public Crate(int heightMm, int bottomMm, int lidMm)
            {
                HeightMm = heightMm;
                BottomMm = bottomMm;
                LidMm = lidMm;
            }
        }

        public enum Outcome { Blocked, InvalidData, NoRoom, Partial, Complete }

        public readonly struct Result
        {
            public readonly CargoFit.Verdict Verdict;
            public readonly Outcome Status;
            public readonly int Loaded;
            // Free internal height after loading, including the empty crate for NoRoom.
            public readonly int? ClearanceMm;

            internal Result(CargoFit.Verdict verdict, Outcome status, int loaded = 0, int? clearanceMm = null)
            {
                Verdict = verdict;
                Status = status;
                Loaded = loaded;
                ClearanceMm = clearanceMm;
            }
        }

        public static Result Pack(Batch batch, Crate crate, CargoFit.Feature? declared)
        {
            var verdict = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (verdict != CargoFit.Verdict.Compatible)
                return new Result(verdict, Outcome.Blocked);

            if (string.IsNullOrWhiteSpace(batch.Id) || batch.Id != batch.Id.Trim() ||
                batch.Count <= 0 || batch.FirstHeightMm <= 0 || batch.IncrementMm <= 0 ||
                crate.HeightMm <= 0 || crate.BottomMm < 0 || crate.LidMm < 0 ||
                (long)crate.BottomMm + crate.LidMm > crate.HeightMm)
                return new Result(verdict, Outcome.InvalidData);

            int available = crate.HeightMm - crate.BottomMm - crate.LidMm;
            if (available < batch.FirstHeightMm)
                return new Result(verdict, Outcome.NoRoom, 0, available);

            // Bound the product by the remaining height before multiplying.
            int remaining = available - batch.FirstHeightMm;
            int extra = Math.Min(batch.Count - 1, remaining / batch.IncrementMm);
            int loaded = checked(1 + extra);
            int clearance = checked(remaining - extra * batch.IncrementMm);
            return new Result(verdict, loaded == batch.Count ? Outcome.Complete : Outcome.Partial,
                loaded, clearance);
        }
    }
}
