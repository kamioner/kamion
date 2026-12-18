using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class ParquetRest
    {
        public enum Status { Unknown, Incompatible, InvalidData, Infeasible, Ready }

        public readonly struct Move
        {
            public readonly string BatchId, RoomId;
            public readonly long Minute;
            public readonly bool Enter;

            public Move(string batchId, string roomId, long minute, bool enter)
            {
                BatchId = batchId;
                RoomId = roomId;
                Minute = minute;
                Enter = enter;
            }
        }

        public readonly struct Stay
        {
            public readonly long From, ReadyAt;
            public readonly long? Until;

            internal Stay(long from, long readyAt, long? until)
            {
                From = from;
                ReadyAt = readyAt;
                Until = until;
            }
        }

        public sealed class Result
        {
            public Status State { get; }
            public long? StartMinute { get; }
            public IReadOnlyList<(string BatchId, Stay? First)> Batches { get; }

            internal Result(Status state, long? start = null,
                List<(string, Stay?)> batches = null)
            {
                State = state;
                StartMinute = start;
                Batches = (batches ?? new List<(string, Stay?)>()).AsReadOnly();
            }
        }

        // Chronological moves, initially outside. An unmatched entry remains open.
        // Equal-minute moves apply in input order before checking presence.
        public static Result Evaluate(CargoFit.Feature? declared, string targetRoom,
            long restMinutes, IReadOnlyList<string> required, IReadOnlyList<Move> moves)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status == CargoFit.Verdict.Unknown) return new Result(Status.Unknown);
            if (fit.Status == CargoFit.Verdict.Incompatible) return new Result(Status.Incompatible);
            if (string.IsNullOrWhiteSpace(targetRoom) || restMinutes < 0 ||
                required == null || required.Count == 0 || moves == null)
                return new Result(Status.InvalidData);

            var first = new SortedDictionary<string, Stay?>(StringComparer.Ordinal);
            foreach (string id in required)
            {
                if (string.IsNullOrWhiteSpace(id) || first.ContainsKey(id))
                    return new Result(Status.InvalidData);
                first.Add(id, null);
            }

            var inside = new Dictionary<string, Move>(StringComparer.Ordinal);
            var changes = new SortedDictionary<long, int>();
            long previous = 0;
            foreach (var move in moves)
            {
                if (move.Minute < previous || string.IsNullOrWhiteSpace(move.BatchId) ||
                    string.IsNullOrWhiteSpace(move.RoomId))
                    return new Result(Status.InvalidData);
                previous = move.Minute;
                if (move.Enter)
                {
                    if (inside.ContainsKey(move.BatchId)) return new Result(Status.InvalidData);
                    inside.Add(move.BatchId, move);
                }
                else
                {
                    if (!inside.TryGetValue(move.BatchId, out var entry) || entry.RoomId != move.RoomId)
                        return new Result(Status.InvalidData);
                    inside.Remove(move.BatchId);
                    Record(entry, move.Minute);
                }
            }

            foreach (var entry in inside.Values)
            {
                if (entry.RoomId != targetRoom || !first.ContainsKey(entry.BatchId)) continue;
                if (entry.Minute > long.MaxValue - restMinutes) return new Result(Status.InvalidData);
                Record(entry, null);
            }

            var batches = new List<(string, Stay?)>();
            foreach (var pair in first) batches.Add((pair.Key, pair.Value));
            int ready = 0;
            foreach (var change in changes)
            {
                ready += change.Value;
                if (ready == first.Count) return new Result(Status.Ready, change.Key, batches);
            }
            return new Result(Status.Infeasible, null, batches);

            void Record(Move entry, long? until)
            {
                if (entry.RoomId != targetRoom || !first.ContainsKey(entry.BatchId) ||
                    (until.HasValue && until.Value - entry.Minute < restMinutes)) return;

                long at = checked(entry.Minute + restMinutes);
                if (!first[entry.BatchId].HasValue)
                    first[entry.BatchId] = new Stay(entry.Minute, at, until);

                // Rest may finish at departure, but [at, until) is then empty.
                if (at == until) return;
                Change(at, 1);
                if (until.HasValue) Change(until.Value, -1);
            }

            void Change(long minute, int delta)
            {
                changes.TryGetValue(minute, out int count);
                changes[minute] = count + delta;
            }
        }
    }
}
