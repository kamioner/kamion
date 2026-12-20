using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class PuppetBoxSpan
    {
        public sealed class Result
        {
            public string ShowId { get; }
            public IReadOnlyList<string> Selected { get; }
            public IReadOnlyList<string> Rejected { get; }
            public int Missing { get; }

            internal Result(string showId, int demand, List<string> eligible, List<string> rejected)
            {
                ShowId = showId;
                eligible.Sort(StringComparer.Ordinal);
                rejected.Sort(StringComparer.Ordinal);
                int count = Math.Min(demand, eligible.Count);
                Selected = eligible.GetRange(0, count).AsReadOnly();
                Rejected = rejected.AsReadOnly();
                Missing = checked(demand - count);
            }
        }

        // Invalid scenarios throw ArgumentException. A valid shortage retains the partial selection.
        public static (CargoFit.Verdict Status, IReadOnlyList<Result> Results) Plan(
            CargoFit.Feature? declared,
            IReadOnlyList<(string Id, int MinMm, int MaxMm)> boxes,
            IReadOnlyList<(string Id, string BoxId, int Demand)> shows,
            IReadOnlyList<(string Id, string ShowId, int HeightMm, bool Damaged)> puppets)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (fit.Status, null);

            if (boxes == null) throw new ArgumentNullException(nameof(boxes));
            if (shows == null) throw new ArgumentNullException(nameof(shows));
            if (puppets == null) throw new ArgumentNullException(nameof(puppets));

            var spans = new Dictionary<string, (int Min, int Max)>(StringComparer.Ordinal);
            foreach (var box in boxes)
            {
                if (string.IsNullOrWhiteSpace(box.Id) || box.MinMm < 0 || box.MaxMm < box.MinMm ||
                    !spans.TryAdd(box.Id, (box.MinMm, box.MaxMm)))
                    throw new ArgumentException("Invalid or duplicate box.", nameof(boxes));
            }

            var groups = new Dictionary<string, (int Min, int Max, List<string> Eligible,
                List<string> Rejected)>(StringComparer.Ordinal);
            foreach (var show in shows)
            {
                if (string.IsNullOrWhiteSpace(show.Id) || show.Demand < 0 || show.BoxId == null ||
                    !spans.TryGetValue(show.BoxId, out var span) ||
                    !groups.TryAdd(show.Id, (span.Min, span.Max, new List<string>(), new List<string>())))
                    throw new ArgumentException("Invalid show or box reference.", nameof(shows));
            }

            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var puppet in puppets)
            {
                if (string.IsNullOrWhiteSpace(puppet.Id) || !ids.Add(puppet.Id) ||
                    puppet.HeightMm <= 0 || puppet.ShowId == null ||
                    !groups.TryGetValue(puppet.ShowId, out var group))
                    throw new ArgumentException("Invalid puppet or show reference.", nameof(puppets));

                if (puppet.Damaged || puppet.HeightMm < group.Min || puppet.HeightMm > group.Max)
                    group.Rejected.Add(puppet.Id);
                else
                    group.Eligible.Add(puppet.Id);
            }

            var results = new List<Result>();
            foreach (var show in shows)
            {
                var group = groups[show.Id];
                results.Add(new Result(show.Id, show.Demand, group.Eligible, group.Rejected));
            }
            return (fit.Status, results.AsReadOnly());
        }
    }
}
