using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class MiniGolfGate
    {
        public readonly struct Window
        {
            public readonly long From, Until;

            public Window(long from, long until)
            {
                From = from;
                Until = until;
            }

            internal bool Valid => From >= 0 && Until > From;
        }

        public readonly struct Gate
        {
            public readonly string Id;
            public readonly long TravelMinutes, CrossingMinutes;
            public readonly Window Open;
            public readonly IReadOnlyList<Window> Blocks;

            public Gate(string id, long travelMinutes, long crossingMinutes,
                Window open, IReadOnlyList<Window> blocks)
            {
                Id = id;
                TravelMinutes = travelMinutes;
                CrossingMinutes = crossingMinutes;
                Open = open;
                Blocks = blocks;
            }
        }

        public readonly struct Passage
        {
            public readonly string GateId;
            public readonly long Arrival, Start, End;
            public long WaitMinutes => Start - Arrival;

            internal Passage(string gateId, long arrival, long start, long end)
            {
                GateId = gateId;
                Arrival = arrival;
                Start = start;
                End = end;
            }
        }

        public enum Outcome { InvalidData, Infeasible, Scheduled }

        public static (CargoFit.Verdict Fit, Outcome? Status, Passage? Trip) Plan(
            CargoFit.Feature? declared, long departure, IReadOnlyList<Gate> gates)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible) return (fit, null, null);
            if (departure < 0 || gates == null) return (fit, Outcome.InvalidData, null);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            Passage? best = null;
            foreach (var gate in gates)
            {
                if (string.IsNullOrWhiteSpace(gate.Id) || !ids.Add(gate.Id) ||
                    gate.TravelMinutes < 0 || gate.TravelMinutes > long.MaxValue - departure ||
                    gate.CrossingMinutes <= 0 || !gate.Open.Valid || gate.Blocks == null)
                    return (fit, Outcome.InvalidData, null);

                var blocks = new List<Window>(gate.Blocks);
                if (blocks.Exists(block => !block.Valid)) return (fit, Outcome.InvalidData, null);
                blocks.Sort((a, b) => a.From.CompareTo(b.From));

                long arrival = departure + gate.TravelMinutes;
                long start = Math.Max(arrival, gate.Open.From);
                foreach (var block in blocks)
                {
                    if (block.Until <= start) continue;
                    // A passage can end exactly at the next closure.
                    if (block.From - start >= gate.CrossingMinutes) break;
                    start = block.Until;
                }

                // Check remaining space before adding the duration, even near long.MaxValue.
                if (gate.Open.Until - start < gate.CrossingMinutes) continue;
                long end = start + gate.CrossingMinutes;
                if (!best.HasValue || end < best.Value.End ||
                    (end == best.Value.End && string.CompareOrdinal(gate.Id, best.Value.GateId) < 0))
                    best = new Passage(gate.Id, arrival, start, end);
            }

            return (fit, best.HasValue ? Outcome.Scheduled : Outcome.Infeasible, best);
        }
    }
}
