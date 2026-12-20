using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace Game.Gameplay
{
    public static class PuppetLampCustody
    {
        public enum Outcome { Completed, InvalidData, SenderMismatch }

        public sealed class Result
        {
            public Outcome Status { get; }
            // Zero-based input index. Null for success or invalid setup.
            public int? ErrorIndex { get; }
            public IReadOnlyDictionary<string, string> Locations { get; }

            internal Result(Outcome status, int? index, SortedDictionary<string, string> state)
            {
                Status = status;
                ErrorIndex = index;
                Locations = state == null ? null : new ReadOnlyDictionary<string, string>(state);
            }
        }

        // The scenario supplies the complete location registry (vehicle, stages, warehouse).
        // Invalid data has no snapshot. A sender mismatch preserves the valid prefix.
        public static (CargoFit.Verdict Verdict, Result Result) Replay(
            CargoFit.Feature? declared, IReadOnlyList<string> locations,
            IReadOnlyList<(string Lamp, string Location)> manifest,
            IReadOnlyList<(long Minute, string Lamp, string From, string To)> transfers)
        {
            var verdict = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (verdict != CargoFit.Verdict.Compatible)
                return (verdict, null);

            Result Invalid(int? index = null) => new Result(Outcome.InvalidData, index, null);
            if (locations == null || locations.Count == 0 || manifest == null || transfers == null)
                return (verdict, Invalid());

            var known = new HashSet<string>(StringComparer.Ordinal);
            foreach (string id in locations)
                if (!ValidId(id) || !known.Add(id))
                    return (verdict, Invalid());

            var state = new SortedDictionary<string, string>(StringComparer.Ordinal);
            foreach (var item in manifest)
            {
                if (!ValidId(item.Lamp) || !known.Contains(item.Location) || state.ContainsKey(item.Lamp))
                    return (verdict, Invalid());
                state.Add(item.Lamp, item.Location);
            }

            var order = new int[transfers.Count];
            for (int i = 0; i < order.Length; i++)
                order[i] = i;
            Array.Sort(order, (a, b) =>
            {
                int time = transfers[a].Minute.CompareTo(transfers[b].Minute);
                return time != 0 ? time : a.CompareTo(b);
            });

            foreach (int i in order)
            {
                var move = transfers[i];
                if (move.Minute < 0 || !ValidId(move.Lamp) || !state.TryGetValue(move.Lamp, out var current)
                    || !known.Contains(move.From) || !known.Contains(move.To) || move.From == move.To)
                    return (verdict, Invalid(i));

                if (current != move.From)
                    return (verdict, new Result(Outcome.SenderMismatch, i, state));
                state[move.Lamp] = move.To;
            }
            return (verdict, new Result(Outcome.Completed, null, state));
        }

        private static bool ValidId(string id) =>
            !string.IsNullOrWhiteSpace(id) && id.Trim() == id;
    }
}
