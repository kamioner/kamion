using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Gameplay
{
    public static class PuzzleDepotSpare
    {
        public readonly struct Line
        {
            public readonly string DieId;
            public readonly string Revision;
            public readonly int Position;
            public readonly long Quantity;

            public Line(string dieId, string revision, int position, long quantity)
            {
                DieId = dieId;
                Revision = revision;
                Position = position;
                Quantity = quantity;
            }

            internal (string, string, int) Key => (DieId, Revision, Position);
        }

        public sealed class Request
        {
            public readonly string Id;
            public readonly IReadOnlyList<Line> Parts;

            public Request(string id, params Line[] parts)
            {
                Id = id;
                Parts = parts;
            }
        }

        public sealed class Result
        {
            public readonly IReadOnlyList<(string Id, bool Shipped)> Decisions;
            public readonly IReadOnlyList<Line> Remaining;

            internal Result(List<(string, bool)> decisions, Line[] remaining)
            {
                Decisions = decisions.AsReadOnly();
                Remaining = Array.AsReadOnly(remaining);
            }
        }

        // List order is arrival order. Each part has one quantity per request.
        public static (CargoFit.Verdict Status, Result Operation) Dispatch(
            CargoFit.Feature? declared, IReadOnlyList<Line> stock, IReadOnlyList<Request> requests)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible) return (fit.Status, null);
            if (stock == null) throw new ArgumentNullException(nameof(stock));
            if (requests == null) throw new ArgumentNullException(nameof(requests));

            var available = new Dictionary<(string, string, int), long>();
            foreach (var line in stock)
            {
                Validate(line, true);
                available.Add(line.Key, line.Quantity);
            }

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var decisions = new List<(string, bool)>();
            foreach (var request in requests)
            {
                if (request == null || !ValidId(request.Id) || !ids.Add(request.Id) ||
                    request.Parts == null || request.Parts.Count == 0)
                    throw new ArgumentException("Invalid or duplicate request.", nameof(requests));

                var keys = new HashSet<(string, string, int)>();
                bool complete = true;
                foreach (var part in request.Parts)
                {
                    Validate(part, false);
                    if (!keys.Add(part.Key))
                        throw new ArgumentException("Duplicate request part.", nameof(requests));
                    if (!available.TryGetValue(part.Key, out long count) || count < part.Quantity)
                        complete = false;
                }

                if (complete)
                {
                    foreach (var part in request.Parts)
                        available[part.Key] = checked(available[part.Key] - part.Quantity);
                }
                decisions.Add((request.Id, complete));
            }

            var remaining = stock.OrderBy(x => x.DieId, StringComparer.Ordinal)
                .ThenBy(x => x.Revision, StringComparer.Ordinal).ThenBy(x => x.Position)
                .Select(x => new Line(x.DieId, x.Revision, x.Position, available[x.Key])).ToArray();
            return (fit.Status, new Result(decisions, remaining));
        }

        private static bool ValidId(string id) =>
            !string.IsNullOrWhiteSpace(id) && id == id.Trim() && !id.Any(char.IsControl);

        private static void Validate(Line line, bool isStock)
        {
            if (!ValidId(line.DieId) || !ValidId(line.Revision) || line.Position <= 0 ||
                line.Quantity < 0 || (!isStock && line.Quantity == 0))
                throw new ArgumentException("Invalid part identifier, position or quantity.");
        }
    }
}
