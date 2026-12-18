using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class ChessRounds
    {
        public readonly struct Round
        {
            public readonly string Id;
            public readonly long StartMinute, EndMinute, PackingMinutes, Boards;

            public Round(string id, long startMinute, long endMinute, long packingMinutes, long boards)
            {
                Id = id;
                StartMinute = startMinute;
                EndMinute = endMinute;
                PackingMinutes = packingMinutes;
                Boards = boards;
            }
        }

        public enum Status { InvalidData, Feasible, Shortage }

        public sealed class Result
        {
            public Status State { get; internal set; }
            public long PeakBoards { get; internal set; }
            public (long Minute, string RoundId, long MissingBoards)? FirstShortage { get; internal set; }
        }

        public static (CargoFit.Verdict Verdict, Result Plan) Check(
            CargoFit.Feature? declared, long availableBoards, IReadOnlyList<Round> rounds)
        {
            var verdict = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (verdict != CargoFit.Verdict.Compatible)
                return (verdict, null);

            var invalid = new Result { State = Status.InvalidData };
            if (availableBoards < 0 || rounds == null)
                return (verdict, invalid);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var events = new List<(long Minute, string Id, long Delta)>();
            foreach (var round in rounds)
            {
                if (string.IsNullOrWhiteSpace(round.Id) || !ids.Add(round.Id) ||
                    round.StartMinute < 0 || round.EndMinute <= round.StartMinute ||
                    round.Boards <= 0 || round.PackingMinutes < 0 ||
                    round.EndMinute > long.MaxValue - round.PackingMinutes)
                    return (verdict, invalid);

                events.Add((round.StartMinute, round.Id, round.Boards));
                events.Add((round.EndMinute + round.PackingMinutes, round.Id, -round.Boards));
            }

            events.Sort((a, b) =>
            {
                int time = a.Minute.CompareTo(b.Minute);
                if (time != 0) return time;
                int phase = Math.Sign(a.Delta).CompareTo(Math.Sign(b.Delta));
                return phase != 0 ? phase : string.CompareOrdinal(a.Id, b.Id);
            });

            var plan = new Result { State = Status.Feasible };
            long reserved = 0;
            foreach (var change in events)
            {
                if (change.Delta > long.MaxValue - reserved)
                    return (verdict, invalid);

                reserved += change.Delta;
                plan.PeakBoards = Math.Max(plan.PeakBoards, reserved);
                // Keep counting demand after the first failed issue to find the full peak.
                if (reserved > availableBoards && !plan.FirstShortage.HasValue)
                {
                    plan.State = Status.Shortage;
                    plan.FirstShortage = (change.Minute, change.Id, reserved - availableBoards);
                }
            }
            return (verdict, plan);
        }
    }
}
