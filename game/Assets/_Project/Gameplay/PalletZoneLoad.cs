using System;
using System.Collections.Generic;
using System.Numerics;

namespace Game.Gameplay
{
    public static class PalletZoneLoad
    {
        // Rear-left origin, +X right, +Y forward. Dimensions include rotation.
        public readonly struct Pallet
        {
            public readonly int XMm, YMm, WidthMm, DepthMm, MassKg;

            public Pallet(int xMm, int yMm, int widthMm, int depthMm, int massKg)
            {
                XMm = xMm;
                YMm = yMm;
                WidthMm = widthMm;
                DepthMm = depthMm;
                MassKg = massKg;
            }
        }

        public readonly struct Zone
        {
            public readonly int StartMm, EndMm, LimitKg;

            public Zone(int startMm, int endMm, int limitKg)
            {
                StartMm = startMm;
                EndMm = endMm;
                LimitKg = limitKg;
            }
        }

        public readonly struct Load
        {
            public readonly Zone Zone;
            public readonly BigInteger Numerator, Denominator;
            public bool OverLimit => Numerator > Zone.LimitKg * Denominator;

            // Display only. Keep the integer part separate even for very large denominators.
            public decimal MassKg
            {
                get
                {
                    var whole = BigInteger.DivRem(Numerator, Denominator, out var remainder);
                    const long scale = 1000000000;
                    return (decimal)whole + (decimal)(remainder * scale / Denominator) / scale;
                }
            }

            internal Load(Zone zone, BigInteger numerator, BigInteger denominator)
            {
                Zone = zone;
                Numerator = numerator;
                Denominator = denominator;
            }

            internal Load Add(Pallet pallet, int overlapMm)
            {
                // Full-width zones cancel the pallet width in the area ratio.
                var factor = pallet.DepthMm / BigInteger.GreatestCommonDivisor(Denominator, pallet.DepthMm);
                var denominator = Denominator * factor;
                var share = denominator / pallet.DepthMm * pallet.MassKg * overlapMm;
                return new Load(Zone, Numerator * factor + share, denominator);
            }
        }

        // Heaviest by kg, first zone on ties, -1 when no cargo was evaluated.
        public static (CargoFit.Verdict Status, IReadOnlyList<Load> Loads, int HeaviestIndex)
            Check(CargoFit.Feature? declared, int floorWidthMm, int floorDepthMm,
                IReadOnlyList<Zone> zones, IReadOnlyList<Pallet> pallets)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (status != CargoFit.Verdict.Compatible) return (status, Array.Empty<Load>(), -1);

            if (floorWidthMm <= 0) throw new ArgumentOutOfRangeException(nameof(floorWidthMm));
            if (floorDepthMm <= 0) throw new ArgumentOutOfRangeException(nameof(floorDepthMm));
            if (zones == null) throw new ArgumentNullException(nameof(zones));
            if (pallets == null) throw new ArgumentNullException(nameof(pallets));

            var loads = new Load[zones.Count];
            int next = 0;
            for (int i = 0; i < loads.Length; i++)
            {
                var zone = zones[i];
                if (zone.StartMm != next || zone.EndMm <= next || zone.LimitKg < 0)
                    throw new ArgumentException("Expected adjacent zones with nonnegative limits.", nameof(zones));
                loads[i] = new Load(zone, 0, 1);
                next = zone.EndMm;
            }
            if (next != floorDepthMm)
                throw new ArgumentException("Zones must cover the entire floor.", nameof(zones));

            for (int i = 0; i < pallets.Count; i++)
            {
                var p = pallets[i];
                if (p.MassKg <= 0 || p.WidthMm <= 0 || p.DepthMm <= 0 ||
                    p.XMm < 0 || p.YMm < 0 || p.XMm > floorWidthMm - p.WidthMm ||
                    p.YMm > floorDepthMm - p.DepthMm)
                    throw new ArgumentException("Invalid pallet or outside floor.", nameof(pallets));

                // Bounds above guarantee that both endpoint sums fit in int.
                for (int j = 0; j < i; j++)
                {
                    var q = pallets[j];
                    if (p.XMm < q.XMm + q.WidthMm && q.XMm < p.XMm + p.WidthMm &&
                        p.YMm < q.YMm + q.DepthMm && q.YMm < p.YMm + p.DepthMm)
                        throw new ArgumentException("Pallets overlap.", nameof(pallets));
                }

                for (int j = 0; j < loads.Length; j++)
                {
                    var zone = loads[j].Zone;
                    int overlap = Math.Min(zone.EndMm, p.YMm + p.DepthMm) - Math.Max(zone.StartMm, p.YMm);
                    if (overlap > 0) loads[j] = loads[j].Add(p, overlap);
                }
            }

            int best = -1;
            for (int i = 0; i < loads.Length; i++)
            {
                var load = loads[i];
                if (load.Numerator > 0 && (best < 0 ||
                    load.Numerator * loads[best].Denominator > loads[best].Numerator * load.Denominator))
                    best = i;
            }
            return (status, Array.AsReadOnly(loads), best);
        }
    }
}
