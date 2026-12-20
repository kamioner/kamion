using System;
using System.Collections.Generic;
using System.Numerics;

namespace Game.Gameplay
{
    public static class ParquetRooms
    {
        public enum Status { InvalidData, Unknown, Incompatible, InsufficientStock, Ready }

        public readonly struct Pattern
        {
            public readonly string Id;
            public readonly long PackMm2;
            public readonly int ReservePermille;
            public readonly long? AvailablePacks;

            public Pattern(string id, long packMm2, int reservePermille, long? availablePacks = null)
            {
                Id = id;
                PackMm2 = packMm2;
                ReservePermille = reservePermille;
                AvailablePacks = availablePacks;
            }
        }

        public readonly struct Zone
        {
            public readonly string Id, PatternId;
            public readonly long WidthMm, LengthMm;

            public Zone(string id, string patternId, long widthMm, long lengthMm)
            {
                Id = id;
                PatternId = patternId;
                WidthMm = widthMm;
                LengthMm = lengthMm;
            }
        }

        public readonly struct Order
        {
            public readonly string PatternId;
            public readonly long AreaMm2, Packs, SurplusMm2;

            internal Order(Pattern pattern, long areaMm2)
            {
                PatternId = pattern.Id;
                AreaMm2 = areaMm2;
                // Keep the fractional reserve until the single ceiling division.
                BigInteger scaled = (BigInteger)areaMm2 * (1000L + pattern.ReservePermille);
                BigInteger divisor = (BigInteger)pattern.PackMm2 * 1000;
                Packs = (long)((scaled + divisor - 1) / divisor);
                SurplusMm2 = checked(Packs * pattern.PackMm2 - areaMm2);
            }
        }

        public static (Status Status, IReadOnlyList<Order> Orders) Plan(
            CargoFit.Feature? declared, IReadOnlyList<Pattern> patterns, IReadOnlyList<Zone> zones)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status == CargoFit.Verdict.Unknown) return (Status.Unknown, Array.Empty<Order>());
            if (fit.Status == CargoFit.Verdict.Incompatible) return (Status.Incompatible, Array.Empty<Order>());

            var invalid = (Status.InvalidData, Array.Empty<Order>());
            if (patterns == null || zones == null || zones.Count == 0) return invalid;

            var catalog = new Dictionary<string, Pattern>(StringComparer.Ordinal);
            foreach (var pattern in patterns)
            {
                if (string.IsNullOrWhiteSpace(pattern.Id) || pattern.PackMm2 <= 0 ||
                    pattern.ReservePermille < 0 || pattern.AvailablePacks < 0 ||
                    catalog.ContainsKey(pattern.Id)) return invalid;
                catalog.Add(pattern.Id, pattern);
            }

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var areas = new SortedDictionary<string, long>(StringComparer.Ordinal);
            try
            {
                foreach (var zone in zones)
                {
                    if (string.IsNullOrWhiteSpace(zone.Id) || !ids.Add(zone.Id) ||
                        zone.PatternId == null || !catalog.ContainsKey(zone.PatternId) ||
                        zone.WidthMm <= 0 || zone.LengthMm <= 0) return invalid;
                    areas.TryGetValue(zone.PatternId, out long previous);
                    areas[zone.PatternId] = checked(previous + zone.WidthMm * zone.LengthMm);
                }

                var orders = new List<Order>(areas.Count);
                bool shortage = false;
                foreach (var area in areas)
                {
                    var pattern = catalog[area.Key];
                    var order = new Order(pattern, area.Value);
                    if (order.Packs > pattern.AvailablePacks) shortage = true;
                    orders.Add(order);
                }

                if (shortage) return (Status.InsufficientStock, Array.Empty<Order>());
                return (Status.Ready, orders.AsReadOnly());
            }
            catch (OverflowException)
            {
                return invalid;
            }
        }
    }
}
