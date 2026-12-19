using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Gameplay
{
    public static class BalloonMeetDrying
    {
        public enum Condition { Unknown, Dry, Wet }

        public readonly struct Mat
        {
            public readonly string Id;
            public readonly string OwnerId;
            public readonly Condition State;

            public Mat(string id, string ownerId, Condition state)
            {
                Id = id;
                OwnerId = ownerId;
                State = state;
            }
        }

        public sealed class Group
        {
            public string OwnerId { get; }
            public Condition State { get; }
            public IReadOnlyList<string> MatIds { get; }
            public int RackCount { get; }

            internal Group(string ownerId, Condition state, string[] ids, int capacity)
            {
                OwnerId = ownerId;
                State = state;
                MatIds = Array.AsReadOnly(ids);
                // Groups are nonempty. Avoid adding capacity to the count.
                RackCount = 1 + (ids.Length - 1) / capacity;
            }
        }

        public sealed class Plan
        {
            public IReadOnlyList<Group> Groups { get; }
            public int TotalRacks { get; }

            internal Plan(Group[] groups)
            {
                Groups = Array.AsReadOnly(groups);
                TotalRacks = groups.Sum(group => group.RackCount);
            }
        }

        // Check the truck first. Invalid manifests on a compatible truck throw
        // ArgumentException. A valid empty manifest needs no racks.
        public static (CargoFit.Verdict Status, Plan Result) Calculate(
            CargoFit.Feature? declared, IReadOnlyList<Mat> mats, int dryCapacity, int wetCapacity)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (status != CargoFit.Verdict.Compatible)
                return (status, null);

            if (mats == null) throw new ArgumentNullException(nameof(mats));
            if (dryCapacity <= 0) throw new ArgumentOutOfRangeException(nameof(dryCapacity));
            if (wetCapacity <= 0) throw new ArgumentOutOfRangeException(nameof(wetCapacity));

            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (var mat in mats)
            {
                if (string.IsNullOrWhiteSpace(mat.Id) || string.IsNullOrWhiteSpace(mat.OwnerId))
                    throw new ArgumentException("Mat and owner IDs are required.", nameof(mats));
                if (!seen.Add(mat.Id))
                    throw new ArgumentException("Duplicate mat ID.", nameof(mats));
                if (mat.State != Condition.Dry && mat.State != Condition.Wet)
                    throw new ArgumentException("Unknown mat condition.", nameof(mats));
            }

            var groups = mats.GroupBy(mat => (mat.OwnerId, mat.State))
                .OrderBy(group => group.Key.OwnerId, StringComparer.Ordinal)
                .ThenBy(group => group.Key.State)
                .Select(group => new Group(group.Key.OwnerId, group.Key.State,
                    group.Select(mat => mat.Id).OrderBy(id => id, StringComparer.Ordinal).ToArray(),
                    group.Key.State == Condition.Dry ? dryCapacity : wetCapacity))
                .ToArray();
            return (status, new Plan(groups));
        }
    }
}
