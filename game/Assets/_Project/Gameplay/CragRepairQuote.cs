using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class CragRepairQuote
    {
        public enum Kind { Repair, Replacement }
        public enum Outcome { Blocked, InvalidData, Unresolved, Complete }

        public readonly struct Damage
        {
            public readonly string Id;
            public readonly long DeadlineMinute;

            public Damage(string id, long deadlineMinute)
            {
                Id = id;
                DeadlineMinute = deadlineMinute;
            }
        }

        public readonly struct Offer
        {
            public readonly string Id, StructureId;
            public readonly Kind Service;
            public readonly long ArrivalMinute, PriceGr, FreightGr;
            public long CostGr => checked(PriceGr + FreightGr);

            public Offer(string id, string structureId, Kind service, long arrivalMinute,
                long priceGr, long freightGr)
            {
                Id = id;
                StructureId = structureId;
                Service = service;
                ArrivalMinute = arrivalMinute;
                PriceGr = priceGr;
                FreightGr = freightGr;
            }
        }

        public sealed class Result
        {
            public readonly CargoFit.Verdict Verdict;
            public readonly Outcome Status;
            public readonly IReadOnlyList<Offer> Selected;
            public readonly IReadOnlyList<string> UnresolvedIds;
            public readonly long TotalGr;

            internal Result(CargoFit.Verdict verdict, Outcome status,
                List<Offer> selected = null, List<string> unresolved = null, long totalGr = 0)
            {
                Verdict = verdict;
                Status = status;
                Selected = selected == null ? Array.Empty<Offer>() : selected.AsReadOnly();
                UnresolvedIds = unresolved == null ? Array.Empty<string>() : unresolved.AsReadOnly();
                TotalGr = totalGr;
            }
        }

        // TotalGr covers only selected offers. Both lists follow damage report order.
        public static Result Evaluate(CargoFit.Feature? declared, IReadOnlyList<Damage> damages,
            IReadOnlyList<Offer> offers)
        {
            var verdict = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (verdict != CargoFit.Verdict.Compatible)
                return new Result(verdict, Outcome.Blocked);

            Result Invalid() => new Result(verdict, Outcome.InvalidData);
            if (damages == null || offers == null) return Invalid();

            var deadlines = new Dictionary<string, long>(StringComparer.Ordinal);
            foreach (var damage in damages)
            {
                if (string.IsNullOrWhiteSpace(damage.Id) || damage.DeadlineMinute < 0 ||
                    !deadlines.TryAdd(damage.Id, damage.DeadlineMinute))
                    return Invalid();
            }

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var best = new Dictionary<string, Offer>(StringComparer.Ordinal);
            foreach (var offer in offers)
            {
                if (string.IsNullOrWhiteSpace(offer.Id) || !ids.Add(offer.Id) ||
                    string.IsNullOrWhiteSpace(offer.StructureId) ||
                    !deadlines.TryGetValue(offer.StructureId, out long deadline) ||
                    (offer.Service != Kind.Repair && offer.Service != Kind.Replacement) ||
                    offer.ArrivalMinute < 0 || offer.PriceGr < 0 || offer.FreightGr < 0 ||
                    offer.PriceGr > long.MaxValue - offer.FreightGr)
                    return Invalid();

                if (offer.ArrivalMinute > deadline) continue;
                if (!best.TryGetValue(offer.StructureId, out var previous) || Better(offer, previous))
                    best[offer.StructureId] = offer;
            }

            long total = 0;
            var selected = new List<Offer>();
            var unresolved = new List<string>();
            foreach (var damage in damages)
            {
                if (!best.TryGetValue(damage.Id, out var winner))
                {
                    unresolved.Add(damage.Id);
                    continue;
                }
                if (winner.CostGr > long.MaxValue - total) return Invalid();
                total += winner.CostGr;
                selected.Add(winner);
            }
            return new Result(verdict, unresolved.Count == 0 ? Outcome.Complete : Outcome.Unresolved,
                selected, unresolved, total);
        }

        private static bool Better(Offer candidate, Offer current)
        {
            if (candidate.CostGr != current.CostGr) return candidate.CostGr < current.CostGr;
            if (candidate.Service != current.Service) return candidate.Service == Kind.Repair;
            return string.CompareOrdinal(candidate.Id, current.Id) < 0;
        }
    }
}
