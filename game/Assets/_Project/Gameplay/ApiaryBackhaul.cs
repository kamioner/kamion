using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class ApiaryBackhaul
    {
        public enum Status { Unknown, Incompatible, InvalidData, NoSolution, Completed }

        public readonly struct Point
        {
            public readonly string Id;
            public readonly int JarPallets, KgPerJarPallet, DrumPallets;

            public Point(string id, int jarPallets, int kgPerJarPallet, int drumPallets)
            {
                Id = id;
                JarPallets = jarPallets;
                KgPerJarPallet = kgPerJarPallet;
                DrumPallets = drumPallets;
            }
        }

        public readonly struct Stop
        {
            public readonly string PointId;
            public readonly int Delivered, Collected, LeftAtPoint;
            public readonly int JarsOnBoard, DrumsOnBoard, LoadKg;

            internal Stop(string id, int delivered, int collected, int left,
                int jars, int drums, int kg)
            {
                PointId = id;
                Delivered = delivered;
                Collected = collected;
                LeftAtPoint = left;
                JarsOnBoard = jars;
                DrumsOnBoard = drums;
                LoadKg = kg;
            }
        }

        // All counts are pallets. A repeat visit sees only stock left on the previous visit.
        public static (Status Status, IReadOnlyList<Stop> Stops) Plan(
            CargoFit.Feature? declared, int slots, int maxKg, int kgPerDrumPallet,
            IReadOnlyList<Point> points, IReadOnlyList<string> route)
        {
            var none = Array.Empty<Stop>();
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status == CargoFit.Verdict.Unknown) return (Status.Unknown, none);
            if (fit.Status != CargoFit.Verdict.Compatible) return (Status.Incompatible, none);
            if (slots <= 0 || maxKg <= 0 || kgPerDrumPallet <= 0 ||
                points == null || route == null || route.Count == 0)
                return (Status.InvalidData, none);

            var stock = new Dictionary<string, Point>(StringComparer.Ordinal);
            foreach (var p in points)
            {
                if (string.IsNullOrWhiteSpace(p.Id) || p.JarPallets < 0 || p.DrumPallets < 0 ||
                    p.KgPerJarPallet < 0 || (p.JarPallets > 0 && p.KgPerJarPallet == 0) ||
                    stock.ContainsKey(p.Id))
                    return (Status.InvalidData, none);
                stock.Add(p.Id, p);
            }

            var visited = new HashSet<string>(StringComparer.Ordinal);
            foreach (var id in route)
            {
                if (id == null || !stock.ContainsKey(id)) return (Status.InvalidData, none);
                visited.Add(id);
            }

            int jars = 0, drums = 0, kg = 0;
            foreach (var p in points)
            {
                if (p.JarPallets == 0) continue;
                // Check remaining capacity before multiplying or adding.
                if (!visited.Contains(p.Id) || p.JarPallets > slots - jars ||
                    p.JarPallets > (maxKg - kg) / p.KgPerJarPallet)
                    return (Status.NoSolution, none);
                jars += p.JarPallets;
                kg += p.JarPallets * p.KgPerJarPallet;
            }

            var stops = new Stop[route.Count];
            for (int i = 0; i < route.Count; i++)
            {
                var p = stock[route[i]];
                jars -= p.JarPallets;
                kg -= p.JarPallets * p.KgPerJarPallet;
                int take = Math.Min(p.DrumPallets,
                    Math.Min(slots - jars - drums, (maxKg - kg) / kgPerDrumPallet));
                drums += take;
                kg += take * kgPerDrumPallet;
                int left = p.DrumPallets - take;
                stock[p.Id] = new Point(p.Id, 0, 0, left);
                stops[i] = new Stop(p.Id, p.JarPallets, take, left, jars, drums, kg);
            }
            return (Status.Completed, Array.AsReadOnly(stops));
        }
    }
}
