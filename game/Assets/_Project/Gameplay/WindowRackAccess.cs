using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class WindowRackAccess
    {
        public readonly struct Window
        {
            public readonly string Id;
            public readonly string SiteId;

            public Window(string id, string siteId)
            {
                Id = id;
                SiteId = siteId;
            }
        }

        public enum Outcome { NotEvaluated, InvalidData, SiteAbsent, InsufficientSpace, Ready }

        public sealed class Plan
        {
            public IReadOnlyList<string> LeftPrefix { get; }
            public IReadOnlyList<string> RightPrefix { get; }
            public IReadOnlyList<string> SetAsideIds { get; }
            public int RequiredSlots => SetAsideIds.Count;

            internal Plan(List<string> left, List<string> right, List<string> setAside)
            {
                LeftPrefix = left.AsReadOnly();
                RightPrefix = right.AsReadOnly();
                SetAsideIds = setAside.AsReadOnly();
            }
        }

        // Both stacks run outside in. Even a blocked plan describes the required moves.
        public static (CargoFit.Verdict Fit, Outcome Status, Plan Access) Evaluate(
            CargoFit.Feature? declared, string siteId, IReadOnlyList<Window> left,
            IReadOnlyList<Window> right, int sharedSlots)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return (fit, Outcome.NotEvaluated, null);

            if (string.IsNullOrWhiteSpace(siteId) || left == null || right == null ||
                sharedSlots < 0 || left.Count < 0 || right.Count < 0 ||
                (long)left.Count + right.Count > int.MaxValue)
                return (fit, Outcome.InvalidData, null);

            var seen = new HashSet<string>(StringComparer.Ordinal);
            int l = PrefixLength(left, siteId, seen);
            int r = PrefixLength(right, siteId, seen);
            if (l < 0 || r < 0)
                return (fit, Outcome.InvalidData, null);
            if (l == 0 && r == 0)
                return (fit, Outcome.SiteAbsent, null);

            // Left then right for reporting. No slot is freed between sides.
            var setAside = new List<string>();
            var leftIds = Collect(left, l, siteId, setAside);
            var rightIds = Collect(right, r, siteId, setAside);
            var plan = new Plan(leftIds, rightIds, setAside);
            return (fit, plan.RequiredSlots <= sharedSlots ? Outcome.Ready : Outcome.InsufficientSpace, plan);
        }

        // The last matching window fixes the shortest prefix. Validate the tail too.
        private static int PrefixLength(IReadOnlyList<Window> stack, string siteId, HashSet<string> seen)
        {
            int length = 0;
            for (int i = 0; i < stack.Count; i++)
            {
                Window window = stack[i];
                if (string.IsNullOrWhiteSpace(window.Id) || string.IsNullOrWhiteSpace(window.SiteId) ||
                    !seen.Add(window.Id))
                    return -1;
                if (window.SiteId == siteId) length = i + 1;
            }
            return length;
        }

        private static List<string> Collect(IReadOnlyList<Window> stack, int length,
            string siteId, List<string> setAside)
        {
            var ids = new List<string>(length);
            for (int i = 0; i < length; i++)
            {
                Window window = stack[i];
                ids.Add(window.Id);
                if (window.SiteId != siteId) setAside.Add(window.Id);
            }
            return ids;
        }
    }
}
