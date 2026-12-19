using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Gameplay
{
    public static class PuzzleDepotSleeves
    {
        public sealed class Box
        {
            public readonly string Id, Edition, Language;

            public Box(string id, string edition, string language)
                => (Id, Edition, Language) = (id, edition, language);
        }

        public sealed class Sleeve
        {
            public readonly string Id, Edition;
            public readonly IReadOnlyList<string> Languages;

            public Sleeve(string id, string edition, IReadOnlyList<string> languages)
                => (Id, Edition, Languages) = (id, edition, languages);
        }

        public sealed class Result
        {
            public readonly IReadOnlyList<(string BoxId, string SleeveId)> Pairs;
            public readonly IReadOnlyList<string> UnmatchedBoxes, UnmatchedSleeves;

            internal Result(Box[] boxes, Sleeve[] sleeves, Dictionary<Box, Sleeve> matches)
            {
                var used = new HashSet<Sleeve>(matches.Values);
                Pairs = boxes.Where(matches.ContainsKey).Select(b => (b.Id, matches[b].Id)).ToArray();
                UnmatchedBoxes = boxes.Where(b => !matches.ContainsKey(b)).Select(b => b.Id).ToArray();
                UnmatchedSleeves = sleeves.Where(s => !used.Contains(s)).Select(s => s.Id).ToArray();
            }
        }

        private static bool Valid(string value)
            => !string.IsNullOrWhiteSpace(value) && value == value.Trim() && !value.Any(char.IsControl);

        // Invalid definitions throw. A valid batch may have zero matches.
        public static (CargoFit.Verdict Status, Result Assignment) Match(
            CargoFit.Feature? declared, IReadOnlyList<Box> boxes, IReadOnlyList<Sleeve> sleeves)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (status != CargoFit.Verdict.Compatible) return (status, null);
            if (boxes == null) throw new ArgumentNullException(nameof(boxes));
            if (sleeves == null) throw new ArgumentNullException(nameof(sleeves));

            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var box in boxes)
                if (box == null || !Valid(box.Id) || !ids.Add(box.Id) ||
                    !Valid(box.Edition) || !Valid(box.Language))
                    throw new ArgumentException("Invalid or duplicate box.", nameof(boxes));

            ids.Clear();
            foreach (var sleeve in sleeves)
                if (sleeve == null || !Valid(sleeve.Id) || !ids.Add(sleeve.Id) ||
                    !Valid(sleeve.Edition) || sleeve.Languages == null || sleeve.Languages.Count == 0 ||
                    !sleeve.Languages.All(Valid) ||
                    sleeve.Languages.Distinct(StringComparer.Ordinal).Count() != sleeve.Languages.Count)
                    throw new ArgumentException("Invalid or duplicate sleeve or language.", nameof(sleeves));

            var orderedBoxes = boxes.OrderBy(b => b.Id, StringComparer.Ordinal).ToArray();
            var orderedSleeves = sleeves.OrderBy(s => s.Id, StringComparer.Ordinal).ToArray();
            var candidates = orderedSleeves.SelectMany(s => s.Languages,
                (s, language) => (s, language)).ToLookup(x => (x.s.Edition, x.language), x => x.s);

            var matches = new Dictionary<Box, Sleeve>();
            var owners = new Dictionary<Sleeve, Box>();
            foreach (var box in orderedBoxes)
                Augment(box, candidates, matches, owners);
            return (status, new Result(orderedBoxes, orderedSleeves, matches));
        }

        // Breadth-first search keeps existing pairs when a free sleeve fits directly.
        private static void Augment(Box start, ILookup<(string, string), Sleeve> candidates,
            Dictionary<Box, Sleeve> matches, Dictionary<Sleeve, Box> owners)
        {
            var queue = new Queue<Box>();
            var parent = new Dictionary<Sleeve, Box>();
            queue.Enqueue(start);
            while (queue.Count > 0)
            {
                var box = queue.Dequeue();
                foreach (var sleeve in candidates[(box.Edition, box.Language)])
                {
                    if (!parent.TryAdd(sleeve, box)) continue;
                    if (owners.TryGetValue(sleeve, out var owner))
                    {
                        queue.Enqueue(owner);
                        continue;
                    }

                    // Flip the alternating path only after reaching a free sleeve.
                    var next = sleeve;
                    while (next != null)
                    {
                        var target = parent[next];
                        matches.TryGetValue(target, out var previous);
                        matches[target] = next;
                        owners[next] = target;
                        next = previous;
                    }
                    return;
                }
            }
        }
    }
}
