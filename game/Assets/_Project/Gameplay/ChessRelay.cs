using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class ChessRelay
    {
        public readonly struct Offer
        {
            public readonly string Id;
            public readonly long PriceGrosz;
            public readonly long FoldingMinutes, LoadingMinutes, DrivingMinutes, SetupMinutes;

            public Offer(string id, long priceGrosz, long foldingMinutes, long loadingMinutes,
                long drivingMinutes, long setupMinutes)
            {
                Id = id;
                PriceGrosz = priceGrosz;
                FoldingMinutes = foldingMinutes;
                LoadingMinutes = loadingMinutes;
                DrivingMinutes = drivingMinutes;
                SetupMinutes = setupMinutes;
            }
        }

        public readonly struct Schedule
        {
            public readonly Offer Offer;
            public readonly long FoldedAt, LoadedAt, ArrivedAt, ReadyAt;
            public readonly long DurationMinutes, LateMinutes;

            internal Schedule(Offer offer, long roundEnd, long nextStart)
            {
                Offer = offer;
                checked
                {
                    FoldedAt = roundEnd + offer.FoldingMinutes;
                    LoadedAt = FoldedAt + offer.LoadingMinutes;
                    ArrivedAt = LoadedAt + offer.DrivingMinutes;
                    ReadyAt = ArrivedAt + offer.SetupMinutes;
                    DurationMinutes = ReadyAt - roundEnd;
                    LateMinutes = Math.Max(0L, ReadyAt - nextStart);
                }
            }
        }

        public sealed class Plan
        {
            public IReadOnlyList<Schedule> Schedules { get; }
            // Null when no offer can meet the deadline, including an empty list.
            public Schedule? Selected { get; }

            internal Plan(Schedule[] schedules, Schedule? selected)
            {
                Schedules = Array.AsReadOnly(schedules);
                Selected = selected;
            }
        }

        // Absolute simulation minutes. A start before the previous round ends
        // is an unreachable deadline. Invalid inputs and overflow throw.
        public static (CargoFit.Verdict Status, Plan Result) Evaluate(
            CargoFit.Feature? declared, long roundEnd, long nextStart, IReadOnlyList<Offer> offers)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (status != CargoFit.Verdict.Compatible) return (status, null);

            if (roundEnd < 0) throw new ArgumentOutOfRangeException(nameof(roundEnd));
            if (nextStart < 0) throw new ArgumentOutOfRangeException(nameof(nextStart));
            if (offers == null) throw new ArgumentNullException(nameof(offers));

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var schedules = new Schedule[offers.Count];
            Schedule? selected = null;
            for (int i = 0; i < schedules.Length; i++)
            {
                Offer offer = offers[i];
                if (string.IsNullOrWhiteSpace(offer.Id) || !ids.Add(offer.Id))
                    throw new ArgumentException($"Missing or duplicate offer ID at index {i}.", nameof(offers));
                if (offer.PriceGrosz < 0 || offer.FoldingMinutes < 0 || offer.LoadingMinutes < 0 ||
                    offer.DrivingMinutes < 0 || offer.SetupMinutes < 0)
                    throw new ArgumentOutOfRangeException(nameof(offers), $"Negative price or duration for {offer.Id}.");

                var schedule = new Schedule(offer, roundEnd, nextStart);
                schedules[i] = schedule;
                if (schedule.LateMinutes != 0) continue;
                if (!selected.HasValue || IsCheaper(offer, selected.Value.Offer))
                    selected = schedule;
            }
            return (status, new Plan(schedules, selected));
        }

        private static bool IsCheaper(Offer candidate, Offer current) =>
            candidate.PriceGrosz < current.PriceGrosz ||
            (candidate.PriceGrosz == current.PriceGrosz && string.CompareOrdinal(candidate.Id, current.Id) < 0);
    }
}
