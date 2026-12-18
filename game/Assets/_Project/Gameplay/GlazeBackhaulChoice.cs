using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class GlazeBackhaulChoice
    {
        public readonly struct Pickup
        {
            public readonly string Id;
            public readonly int Slots;
            public readonly long MassG, ArrivalMinute, OpenMinute, CloseMinute, ServiceMinutes,
                ReturnMinutes, PayGr, FeesGr, ExtraMl;

            public Pickup(string id, int slots, long massG, long arrivalMinute, long openMinute,
                long closeMinute, long serviceMinutes, long returnMinutes, long payGr, long feesGr, long extraMl)
            {
                Id = id;
                Slots = slots;
                MassG = massG;
                ArrivalMinute = arrivalMinute;
                OpenMinute = openMinute;
                CloseMinute = closeMinute;
                ServiceMinutes = serviceMinutes;
                ReturnMinutes = returnMinutes;
                PayGr = payGr;
                FeesGr = feesGr;
                ExtraMl = extraMl;
            }
        }

        [Flags]
        public enum Rejection
        {
            None = 0, Slots = 1, Mass = 2, Window = 4, LateReturn = 8,
            NonPositiveMargin = 16, LowerMargin = 32, LostTie = 64
        }

        public sealed class Settlement
        {
            public Pickup Offer { get; }
            public long ReturnMinute { get; }
            public long FuelGr { get; }
            public long MarginGr { get; }
            public Rejection Reasons { get; internal set; }

            internal Settlement(Pickup offer, int freeSlots, long freeMassG, long deadlineMinute, int priceGrPerL)
            {
                Offer = offer;
                long start = Math.Max(offer.ArrivalMinute, offer.OpenMinute);
                long end = checked(start + offer.ServiceMinutes);
                ReturnMinute = checked(end + offer.ReturnMinutes);
                // The product of Int64 ml and a positive Int32 price fits exactly in decimal.
                FuelGr = checked((long)decimal.Ceiling((decimal)offer.ExtraMl * priceGrPerL / 1000m));
                MarginGr = checked(offer.PayGr - offer.FeesGr - FuelGr);

                if (offer.Slots > freeSlots) Reasons |= Rejection.Slots;
                if (offer.MassG > freeMassG) Reasons |= Rejection.Mass;
                if (start >= offer.CloseMinute || end > offer.CloseMinute) Reasons |= Rejection.Window;
                if (ReturnMinute > deadlineMinute) Reasons |= Rejection.LateReturn;
                if (MarginGr <= 0) Reasons |= Rejection.NonPositiveMargin;
            }
        }

        public sealed class Result
        {
            // Null means the truck returns without a pickup.
            public Settlement Selected { get; }
            public IReadOnlyList<Settlement> Settlements { get; }

            internal Result(Settlement selected, List<Settlement> rows)
            {
                Selected = selected;
                Settlements = rows.AsReadOnly();
            }
        }

        public static (CargoFit.Verdict Status, Result Choice) Choose(CargoFit.Feature? declared,
            int freeSlots, long freeMassG, long deadlineMinute, int priceGrPerL, IReadOnlyList<Pickup> offers)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible) return (fit.Status, null);

            if (offers == null) throw new ArgumentNullException(nameof(offers));
            if (freeSlots < 0) throw new ArgumentOutOfRangeException(nameof(freeSlots));
            if (freeMassG < 0) throw new ArgumentOutOfRangeException(nameof(freeMassG));
            if (deadlineMinute < 0) throw new ArgumentOutOfRangeException(nameof(deadlineMinute));
            if (priceGrPerL <= 0) throw new ArgumentOutOfRangeException(nameof(priceGrPerL));

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var rows = new List<Settlement>(offers.Count);
            Settlement best = null;
            foreach (var o in offers)
            {
                if (string.IsNullOrWhiteSpace(o.Id) || !ids.Add(o.Id))
                    throw new ArgumentException("Missing or duplicate pickup ID.", nameof(offers));
                if (o.Slots <= 0 || o.MassG <= 0 || o.ArrivalMinute < 0 || o.OpenMinute < 0 ||
                    o.CloseMinute <= o.OpenMinute || o.ServiceMinutes < 0 || o.ReturnMinutes < 0 ||
                    o.PayGr < 0 || o.FeesGr < 0 || o.ExtraMl < 0)
                    throw new ArgumentOutOfRangeException(nameof(offers), o.Id);

                var row = new Settlement(o, freeSlots, freeMassG, deadlineMinute, priceGrPerL);
                rows.Add(row);
                if (row.Reasons != Rejection.None) continue;
                if (best == null || row.MarginGr > best.MarginGr ||
                    (row.MarginGr == best.MarginGr && string.CompareOrdinal(o.Id, best.Offer.Id) < 0))
                    best = row;
            }

            foreach (var row in rows)
                if (row != best && row.Reasons == Rejection.None)
                    row.Reasons = row.MarginGr == best.MarginGr ? Rejection.LostTie : Rejection.LowerMargin;

            return (fit.Status, new Result(best, rows));
        }
    }
}
