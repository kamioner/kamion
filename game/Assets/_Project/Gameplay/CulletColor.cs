using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class CulletColor
    {
        public readonly struct Container
        {
            public readonly string Id;
            public readonly string Color;
            public readonly long MassG;

            public Container(string id, string color, long massG)
            {
                Id = id;
                Color = color;
                MassG = massG;
            }
        }

        public enum StopReason { EndOfRoute, ForbiddenColor, MassLimit }

        public readonly struct Result
        {
            // Route indices [0, Count) are loaded. Count also locates the first rejection.
            public readonly int Count;
            public readonly long MassG;
            public readonly StopReason Reason;

            internal Result(int count, long massG, StopReason reason)
            {
                Count = count;
                MassG = massG;
                Reason = reason;
            }
        }

        // Same color always fits. Other colors require a directed (target, source) entry.
        // Validate even the unused suffix so invalid data cannot look like a blocked trip.
        public static (CargoFit.Verdict Status, Result? Load) Plan(
            CargoFit.Feature? declared, string target, long limitG,
            IReadOnlyList<(string Target, string Source)> allowed,
            IReadOnlyList<Container> route)
        {
            var status = CargoFit.Check(CargoFit.Feature.LooseBulk, declared).Status;
            if (status != CargoFit.Verdict.Compatible) return (status, null);

            RequireId(target, nameof(target));
            if (limitG < 0) throw new ArgumentOutOfRangeException(nameof(limitG));
            if (allowed == null) throw new ArgumentNullException(nameof(allowed));
            if (route == null) throw new ArgumentNullException(nameof(route));

            var pairs = new HashSet<(string, string)>();
            foreach (var pair in allowed)
            {
                RequireId(pair.Target, nameof(allowed));
                RequireId(pair.Source, nameof(allowed));
                if (!pairs.Add(pair))
                    throw new ArgumentException("Duplicate color pair.", nameof(allowed));
            }

            var ids = new HashSet<string>(StringComparer.Ordinal);
            long massG = 0;
            int count = 0;
            var reason = StopReason.EndOfRoute;
            foreach (var bin in route)
            {
                RequireId(bin.Id, nameof(route));
                RequireId(bin.Color, nameof(route));
                if (!ids.Add(bin.Id))
                    throw new ArgumentException("Duplicate container ID.", nameof(route));
                if (bin.MassG <= 0)
                    throw new ArgumentOutOfRangeException(nameof(route), "Mass must be positive.");

                if (reason != StopReason.EndOfRoute) continue;
                // Color takes precedence. Compare remaining capacity before adding to avoid overflow.
                if (bin.Color != target && !pairs.Contains((target, bin.Color)))
                    reason = StopReason.ForbiddenColor;
                else if (bin.MassG > limitG - massG)
                    reason = StopReason.MassLimit;
                else
                {
                    massG += bin.MassG;
                    count++;
                }
            }
            return (status, new Result(count, massG, reason));
        }

        private static void RequireId(string id, string parameter)
        {
            if (string.IsNullOrWhiteSpace(id) || id != id.Trim())
                throw new ArgumentException("Expected a non-empty, trimmed ID.", parameter);
        }
    }
}
