using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class BalloonMeetSleeves
    {
        public readonly struct Item
        {
            public readonly string Id;
            public readonly int WidthMm;
            public readonly int LengthMm;

            public Item(string id, int widthMm, int lengthMm)
            {
                Id = id;
                WidthMm = widthMm;
                LengthMm = lengthMm;
            }
        }

        public readonly struct Assignment
        {
            public readonly string RequestId;
            // Null means that no remaining sleeve fits this request.
            public readonly string SleeveId;

            internal Assignment(string requestId, string sleeveId)
            {
                RequestId = requestId;
                SleeveId = sleeveId;
            }
        }

        // Invalid definitions throw before allocation. IDs are unique within each list.
        public static (CargoFit.Verdict Status, IReadOnlyList<Assignment> Assignments) Assign(
            CargoFit.Feature? declared, IReadOnlyList<Item> requests, IReadOnlyList<Item> sleeves)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (status != CargoFit.Verdict.Compatible)
                return (status, null);

            Validate(requests, nameof(requests));
            Validate(sleeves, nameof(sleeves));

            var available = new List<Item>(sleeves);
            available.Sort((a, b) =>
            {
                int byLength = a.LengthMm.CompareTo(b.LengthMm);
                return byLength != 0 ? byLength : string.CompareOrdinal(a.Id, b.Id);
            });

            var result = new Assignment[requests.Count];
            for (int i = 0; i < requests.Count; i++)
            {
                Item request = requests[i];
                string selected = null;
                for (int j = 0; j < available.Count; j++)
                {
                    Item sleeve = available[j];
                    if (sleeve.WidthMm < request.WidthMm || sleeve.LengthMm < request.LengthMm)
                        continue;

                    selected = sleeve.Id;
                    available.RemoveAt(j);
                    break;
                }
                result[i] = new Assignment(request.Id, selected);
            }
            return (status, Array.AsReadOnly(result));
        }

        static void Validate(IReadOnlyList<Item> items, string parameter)
        {
            if (items == null) throw new ArgumentNullException(parameter);
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (Item item in items)
            {
                if (string.IsNullOrWhiteSpace(item.Id) || item.Id != item.Id.Trim() || !ids.Add(item.Id))
                    throw new ArgumentException("Expected a unique, nonblank, trimmed ID.", parameter);
                if (item.WidthMm <= 0 || item.LengthMm <= 0)
                    throw new ArgumentOutOfRangeException(parameter, "Dimensions must be positive in mm.");
            }
        }
    }
}
