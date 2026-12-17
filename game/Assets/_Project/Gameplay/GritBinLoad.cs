using System;

namespace Game.Gameplay
{
    public static class GritBinLoad
    {
        public enum Outcome { InvalidInput, Unknown, Incompatible, NoCapacity, Planned }

        [Flags]
        public enum Limit { None = 0, Order = 1, Mass = 2, Volume = 4 }

        public readonly struct Result
        {
            public readonly Outcome Status;
            public readonly int LoadKg;
            public readonly int RemainingKg;
            public readonly Limit Binding;

            internal Result(Outcome status, int loadKg, int remainingKg, Limit binding)
            {
                Status = status;
                LoadKg = loadKg;
                RemainingKg = remainingKg;
                Binding = binding;
            }
        }

        // InvalidInput nie określa reszty. Bez zgodności całe zamówienie pozostaje do realizacji.
        public static Result Plan(string orderId, int orderKg, int tareKg, int grossLimitKg,
            int capacityLitres, int densityKgPerM3, CargoFit.Feature? declared)
        {
            if (string.IsNullOrWhiteSpace(orderId) || orderKg <= 0 || tareKg < 0 ||
                grossLimitKg < 0 || capacityLitres < 0 || densityKgPerM3 <= 0)
                return new Result(Outcome.InvalidInput, 0, 0, Limit.None);

            var fit = CargoFit.Check(CargoFit.Feature.LooseBulk, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
            {
                var status = fit.Status == CargoFit.Verdict.Unknown ? Outcome.Unknown : Outcome.Incompatible;
                return new Result(status, 0, orderKg, Limit.None);
            }

            int massKg = Math.Max(0, grossLimitKg - tareKg);
            // Iloczyn dwóch nieujemnych int mieści się w long. Dzielimy tylko raz.
            long volumeKg = checked((long)capacityLitres * densityKgPerM3) / 1000;
            int loadKg = checked((int)Math.Min(volumeKg, Math.Min(massKg, orderKg)));

            Limit binding = Limit.None;
            if (loadKg == orderKg) binding |= Limit.Order;
            if (loadKg == massKg) binding |= Limit.Mass;
            if (loadKg == volumeKg) binding |= Limit.Volume;

            return new Result(loadKg == 0 ? Outcome.NoCapacity : Outcome.Planned,
                loadKg, orderKg - loadKg, binding);
        }
    }
}
