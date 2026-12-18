using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class StageFreightStrike
    {
        public readonly struct Crew
        {
            public readonly string Id;
            public readonly long PackingMinutes;

            public Crew(string id, long packingMinutes)
            {
                Id = id;
                PackingMinutes = packingMinutes;
            }
        }

        public enum Outcome { Unknown, Incompatible, InvalidData, GateMissed, Feasible }

        public readonly struct Result
        {
            public readonly Outcome Status;
            public readonly string LastCrewId;
            public readonly long ReadyMinute;
            public readonly long PickupMinute;
            public readonly long FinishMinute;
            public readonly long LateMinutes;

            internal Result(Outcome status, string lastCrewId = null, long ready = 0,
                long pickup = 0, long finish = 0, long late = 0)
            {
                Status = status;
                LastCrewId = lastCrewId;
                ReadyMinute = ready;
                PickupMinute = pickup;
                FinishMinute = finish;
                LateMinutes = late;
            }
        }

        // Absolute simulation minutes. GateMissed retains the earliest attempted schedule.
        public static Result Plan(CargoFit.Feature? declared, IReadOnlyList<Crew> crews,
            long concertEnd, long arrival, long loadingMinutes, long gateClose)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return new Result(fit.Status == CargoFit.Verdict.Incompatible
                    ? Outcome.Incompatible : Outcome.Unknown);

            if (crews == null || crews.Count == 0 || concertEnd < 0 || arrival < 0 ||
                loadingMinutes <= 0 || gateClose < 0)
                return new Result(Outcome.InvalidData);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            Crew last = default;
            foreach (var crew in crews)
            {
                if (string.IsNullOrWhiteSpace(crew.Id) || !ids.Add(crew.Id) ||
                    crew.PackingMinutes < 0)
                    return new Result(Outcome.InvalidData);

                if (last.Id == null || crew.PackingMinutes > last.PackingMinutes ||
                    (crew.PackingMinutes == last.PackingMinutes &&
                     string.CompareOrdinal(crew.Id, last.Id) < 0))
                    last = crew;
            }

            if (last.PackingMinutes > long.MaxValue - concertEnd)
                return new Result(Outcome.InvalidData);
            long ready = concertEnd + last.PackingMinutes;
            long pickup = Math.Max(ready, arrival);
            if (loadingMinutes > long.MaxValue - pickup)
                return new Result(Outcome.InvalidData);

            // [pickup, finish) may end exactly at gateClose.
            long finish = pickup + loadingMinutes;
            long late = Math.Max(0L, finish - gateClose);
            return new Result(late == 0 ? Outcome.Feasible : Outcome.GateMissed,
                last.Id, ready, pickup, finish, late);
        }
    }
}
