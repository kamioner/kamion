using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class ArchiveRuns
    {
        public readonly struct Run
        {
            public readonly string DepartmentId;
            public readonly string RecipientId;
            public readonly int First;
            public readonly int Last;
            public int BoxCount => checked(Last - First + 1);

            internal Run(string departmentId, string recipientId, int first, int last)
            {
                DepartmentId = departmentId;
                RecipientId = recipientId;
                First = first;
                Last = last;
            }
        }

        // One box per positive signature number within a department and recipient.
        // Manifest order is authoritative, even when numbers decrease.
        public static (CargoFit.Verdict Status, IReadOnlyList<Run> Runs) Split(
            CargoFit.Feature? declared,
            IReadOnlyList<(string DepartmentId, string RecipientId, int Number)> manifest)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (status != CargoFit.Verdict.Compatible)
                return (status, null);
            if (manifest == null)
                throw new ArgumentNullException(nameof(manifest));

            var seen = new HashSet<(string, string, int)>();
            var runs = new List<Run>();
            foreach (var box in manifest)
            {
                var (department, recipient, number) = box;
                if (string.IsNullOrWhiteSpace(department) || string.IsNullOrWhiteSpace(recipient))
                    throw new ArgumentException("Missing department or recipient ID.", nameof(manifest));
                if (number <= 0)
                    throw new ArgumentOutOfRangeException(nameof(manifest), number, "Expected a positive number.");
                if (!seen.Add(box))
                    throw new ArgumentException("Duplicate archive signature.", nameof(manifest));

                if (runs.Count > 0)
                {
                    var previous = runs[runs.Count - 1];
                    if (previous.DepartmentId == department && previous.RecipientId == recipient &&
                        (long)previous.Last + 1 == number)
                    {
                        runs[runs.Count - 1] = new Run(department, recipient, previous.First, number);
                        continue;
                    }
                }
                runs.Add(new Run(department, recipient, number, number));
            }
            return (status, runs.AsReadOnly());
        }
    }
}
