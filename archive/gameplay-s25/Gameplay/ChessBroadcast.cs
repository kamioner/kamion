using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class ChessBroadcast
    {
        public sealed class Station
        {
            public string Id;
            public IReadOnlyList<long> SectionsMm;
            public long StartSlackMm;
            public long EndSlackMm;
        }

        public sealed class Cable
        {
            public string Id;
            public long LengthMm;
        }

        public readonly struct Assignment
        {
            public readonly string StationId;
            public readonly long RequiredMm;
            public readonly string CableId;
            public readonly long? LengthMm;
            public bool Missing => CableId == null;

            internal Assignment(string id, long required, Cable cable)
            {
                StationId = id;
                RequiredMm = required;
                CableId = cable?.Id;
                LengthMm = cable?.LengthMm;
            }
        }

        public sealed class Plan
        {
            public IReadOnlyList<Assignment> Assignments { get; }
            public int MissingCount { get; }
            public bool Feasible => MissingCount == 0;

            internal Plan(List<Assignment> rows, int missing)
            {
                Assignments = rows.AsReadOnly();
                MissingCount = missing;
            }
        }

        // Invalid definitions throw ArgumentException, arithmetic overflow throws
        // OverflowException. A shortage is a valid, partial plan.
        public static (CargoFit.Verdict Status, Plan Result) Allocate(
            CargoFit.Feature? declared, IReadOnlyList<Station> stations, IReadOnlyList<Cable> cables)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (status != CargoFit.Verdict.Compatible) return (status, null);
            if (stations == null) throw new ArgumentNullException(nameof(stations));
            if (cables == null) throw new ArgumentNullException(nameof(cables));

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var routes = new List<(string Id, long Required)>();
            foreach (var station in stations)
            {
                if (string.IsNullOrWhiteSpace(station?.Id) || !ids.Add(station.Id) ||
                    station.SectionsMm == null || station.SectionsMm.Count == 0 ||
                    station.StartSlackMm < 0 || station.EndSlackMm < 0)
                    throw new ArgumentException("Invalid or duplicate station.", nameof(stations));

                long required = checked(station.StartSlackMm + station.EndSlackMm);
                foreach (long section in station.SectionsMm)
                {
                    if (section <= 0) throw new ArgumentOutOfRangeException(nameof(stations));
                    required = checked(required + section);
                }
                routes.Add((station.Id, required));
            }

            ids.Clear();
            var stock = new List<Cable>();
            foreach (var cable in cables)
            {
                if (string.IsNullOrWhiteSpace(cable?.Id) || !ids.Add(cable.Id) || cable.LengthMm <= 0)
                    throw new ArgumentException("Invalid or duplicate cable.", nameof(cables));
                stock.Add(cable);
            }

            routes.Sort((x, y) => x.Required != y.Required
                ? y.Required.CompareTo(x.Required) : string.CompareOrdinal(x.Id, y.Id));
            stock.Sort((x, y) => x.LengthMm != y.LengthMm
                ? y.LengthMm.CompareTo(x.LengthMm) : string.CompareOrdinal(y.Id, x.Id));

            // Requirements only decrease. Push newly eligible cables in descending
            // order so the top is the shortest fit, then the lowest ordinal ID.
            var eligible = new Stack<Cable>();
            var rows = new List<Assignment>();
            int next = 0, missing = 0;
            foreach (var route in routes)
            {
                while (next < stock.Count && stock[next].LengthMm >= route.Required)
                    eligible.Push(stock[next++]);
                Cable chosen = eligible.Count == 0 ? null : eligible.Pop();
                if (chosen == null) missing++;
                rows.Add(new Assignment(route.Id, route.Required, chosen));
            }
            return (status, new Plan(rows, missing));
        }
    }
}
