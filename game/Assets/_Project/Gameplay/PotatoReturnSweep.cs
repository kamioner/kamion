using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class PotatoReturnSweep
    {
        public readonly struct Point
        {
            public readonly string Id;
            public readonly int Count;
            public readonly long CrateKg;

            public Point(string id, int count, long crateKg)
            {
                Id = id;
                Count = count;
                CrateKg = crateKg;
            }
        }

        public readonly struct Pickup
        {
            public readonly string Id;
            public readonly int Taken;
            public readonly int Remaining;

            internal Pickup(Point point, int taken)
            {
                Id = point.Id;
                Taken = taken;
                Remaining = point.Count - taken;
            }
        }

        // Input order defines the route. An empty pickup is valid even at zero capacity.
        public static (CargoFit.Verdict Status, IReadOnlyList<Pickup> Pickups) Plan(
            CargoFit.Feature? declared, int slots, long capacityKg, IReadOnlyList<Point> points)
        {
            var verdict = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (verdict != CargoFit.Verdict.Compatible)
                return (verdict, Array.Empty<Pickup>());

            if (slots < 0) throw new ArgumentOutOfRangeException(nameof(slots));
            if (capacityKg < 0) throw new ArgumentOutOfRangeException(nameof(capacityKg));
            if (points == null) throw new ArgumentNullException(nameof(points));

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var pickups = new Pickup[points.Count];
            for (int i = 0; i < pickups.Length; i++)
            {
                var point = points[i];
                if (string.IsNullOrWhiteSpace(point.Id) || !ids.Add(point.Id))
                    throw new ArgumentException("Expected a unique, nonblank point ID.", nameof(points));
                if (point.Count < 0 || point.CrateKg <= 0)
                    throw new ArgumentOutOfRangeException(nameof(points));

                // Bound the count before multiplication so even long.MaxValue kg is safe.
                int taken = (int)Math.Min(Math.Min(slots, point.Count), capacityKg / point.CrateKg);
                slots -= taken;
                capacityKg -= checked(taken * point.CrateKg);
                pickups[i] = new Pickup(point, taken);
            }

            return (verdict, Array.AsReadOnly(pickups));
        }
    }
}
