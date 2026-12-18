using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class StandStairPairs
    {
        public enum Side { Left, Right }

        public readonly struct Package
        {
            public readonly string Id;
            public readonly string Version;
            public readonly int HeightMm;
            public readonly Side StairSide;

            public Package(string id, string version, int heightMm, Side side)
            {
                Id = id;
                Version = version;
                HeightMm = heightMm;
                StairSide = side;
            }
        }

        public sealed class Result
        {
            public IReadOnlyList<(string LeftId, string RightId)> Pairs { get; }
            public IReadOnlyList<string> UnpairedIds { get; }

            internal Result(List<(string, string)> pairs, List<string> unpaired)
            {
                Pairs = pairs.AsReadOnly();
                UnpairedIds = unpaired.AsReadOnly();
            }
        }

        private sealed class Group
        {
            internal readonly List<string> Left = new List<string>();
            internal readonly List<string> Right = new List<string>();
        }

        // Invalid manifests throw only after the pallet check. Missing partners are valid.
        public static (CargoFit.Verdict Status, Result Match) MatchPackages(
            CargoFit.Feature? declared, IReadOnlyList<Package> packages)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (fit.Status, null);

            if (packages == null) throw new ArgumentNullException(nameof(packages));
            var ids = new HashSet<string>(StringComparer.Ordinal);
            var groups = new Dictionary<(string Version, int HeightMm), Group>();
            foreach (var package in packages)
            {
                if (string.IsNullOrWhiteSpace(package.Id) || !ids.Add(package.Id))
                    throw new ArgumentException("Expected a unique package ID.", nameof(packages));
                if (string.IsNullOrWhiteSpace(package.Version))
                    throw new ArgumentException("Missing stair version.", nameof(packages));
                if (package.HeightMm <= 0)
                    throw new ArgumentOutOfRangeException(nameof(packages), "Expected positive height in mm.");
                if (package.StairSide != Side.Left && package.StairSide != Side.Right)
                    throw new ArgumentOutOfRangeException(nameof(packages), "Invalid stair side.");

                var key = (package.Version, package.HeightMm);
                if (!groups.TryGetValue(key, out var group))
                {
                    group = new Group();
                    groups.Add(key, group);
                }
                (package.StairSide == Side.Left ? group.Left : group.Right).Add(package.Id);
            }

            var pairs = new List<(string LeftId, string RightId)>();
            var unpaired = new List<string>();
            foreach (var group in groups.Values)
            {
                group.Left.Sort(StringComparer.Ordinal);
                group.Right.Sort(StringComparer.Ordinal);
                int count = Math.Min(group.Left.Count, group.Right.Count);
                for (int i = 0; i < count; i++)
                    pairs.Add((group.Left[i], group.Right[i]));

                var longer = group.Left.Count > count ? group.Left : group.Right;
                for (int i = count; i < longer.Count; i++)
                    unpaired.Add(longer[i]);
            }

            pairs.Sort((a, b) => string.CompareOrdinal(a.LeftId, b.LeftId));
            unpaired.Sort(StringComparer.Ordinal);
            return (fit.Status, new Result(pairs, unpaired));
        }
    }
}
