using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Gameplay
{
    public static class ReliefMapSwap
    {
        public enum Outcome { Blocked, InvalidData, Complete, Shortage }

        public readonly struct Section
        {
            public readonly string Id, ReliefCode;
            public readonly int Edition, X, Y;
            public readonly bool Damaged;

            public Section(string id, int edition, int x, int y, string reliefCode, bool damaged)
            {
                Id = id;
                Edition = edition;
                X = x;
                Y = y;
                ReliefCode = reliefCode;
                Damaged = damaged;
            }

            internal (int, int, int, string) Key => (Edition, X, Y, ReliefCode);
        }

        // Old.Id identifies the request. Stop and grid indices are zero-based.
        public readonly struct Request
        {
            public readonly int Stop;
            public readonly string SchoolId;
            public readonly Section Old;

            public Request(int stop, string schoolId, Section old)
            {
                Stop = stop;
                SchoolId = schoolId;
                Old = old;
            }
        }

        public sealed class Result
        {
            public CargoFit.Verdict Verdict { get; }
            public Outcome Status { get; }
            public IReadOnlyList<(Request Request, Section Replacement)> Pairs { get; }
            public IReadOnlyList<Request> Unfulfilled { get; }
            public IReadOnlyList<Section> Remaining { get; }
            public IReadOnlyList<Section> Isolated { get; }

            internal Result(CargoFit.Verdict verdict, Outcome status,
                List<(Request, Section)> pairs = null, List<Request> pending = null,
                List<Section> remaining = null, List<Section> isolated = null)
            {
                Verdict = verdict;
                Status = status;
                Pairs = pairs?.ToArray() ?? Array.Empty<(Request, Section)>();
                Unfulfilled = pending?.ToArray() ?? Array.Empty<Request>();
                Remaining = remaining?.ToArray() ?? Array.Empty<Section>();
                Isolated = isolated?.ToArray() ?? Array.Empty<Section>();
            }
        }

        public static Result Process(CargoFit.Feature? declared, IReadOnlyList<Request> requests,
            IReadOnlyList<Section> stock)
        {
            var verdict = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (verdict != CargoFit.Verdict.Compatible)
                return new Result(verdict, Outcome.Blocked);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            bool Valid(Section s) => s.Edition > 0 && s.X >= 0 && s.Y >= 0 &&
                !string.IsNullOrWhiteSpace(s.ReliefCode) &&
                !string.IsNullOrWhiteSpace(s.Id) && ids.Add(s.Id);

            if (requests == null || stock == null || requests.Count > int.MaxValue - stock.Count ||
                requests.Any(r => r.Stop < 0 || string.IsNullOrWhiteSpace(r.SchoolId) ||
                    !r.Old.Damaged || !Valid(r.Old)) || stock.Any(s => !Valid(s)))
                return new Result(verdict, Outcome.InvalidData);

            var isolated = requests.Select(r => r.Old).Concat(stock.Where(s => s.Damaged))
                .OrderBy(s => s.Id, StringComparer.Ordinal).ToList();
            var available = stock.Where(s => !s.Damaged).OrderBy(s => s.Id, StringComparer.Ordinal)
                .GroupBy(s => s.Key).ToDictionary(group => group.Key, group => new Queue<Section>(group));

            var pairs = new List<(Request, Section)>();
            var pending = new List<Request>();
            foreach (var request in requests.OrderBy(r => r.Stop).ThenBy(r => r.Old.Id, StringComparer.Ordinal))
            {
                if (available.TryGetValue(request.Old.Key, out var queue) && queue.Count > 0)
                    pairs.Add((request, queue.Dequeue()));
                else
                    pending.Add(request);
            }

            var remaining = available.Values.SelectMany(q => q).OrderBy(s => s.Id, StringComparer.Ordinal).ToList();
            return new Result(verdict, pending.Count == 0 ? Outcome.Complete : Outcome.Shortage,
                pairs, pending, remaining, isolated);
        }
    }
}
