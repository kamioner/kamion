using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class RailExpoFlip
    {
        public readonly struct Module
        {
            public readonly string Id;
            public readonly string Left;
            public readonly string Right;
            public readonly bool CanFlip;

            public Module(string id, string left, string right, bool canFlip)
            {
                Id = id;
                Left = left;
                Right = right;
                CanFlip = canFlip;
            }
        }

        public enum Outcome { InvalidInput, Impossible, Solved }

        public sealed class Plan
        {
            public int FlipCount { get; }
            // Index matches the input order. True swaps left and right.
            public IReadOnlyList<bool> Flipped { get; }

            internal Plan(int flipCount, bool[] flipped)
            {
                FlipCount = flipCount;
                Flipped = Array.AsReadOnly(flipped);
            }
        }

        public static (CargoFit.Verdict Verdict, Outcome? Status, Plan Solution) Solve(
            CargoFit.Feature? declared, IReadOnlyList<Module> modules, string entrance, string exit)
        {
            var verdict = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (verdict != CargoFit.Verdict.Compatible)
                return (verdict, null, null);

            if (modules == null || modules.Count <= 0 ||
                string.IsNullOrWhiteSpace(entrance) || string.IsNullOrWhiteSpace(exit))
                return (verdict, Outcome.InvalidInput, null);

            // Validate even the suffix after an impossible connection.
            var ids = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < modules.Count; i++)
            {
                var module = modules[i];
                if (string.IsNullOrWhiteSpace(module.Id) || !ids.Add(module.Id) ||
                    string.IsNullOrWhiteSpace(module.Left) || string.IsNullOrWhiteSpace(module.Right))
                    return (verdict, Outcome.InvalidInput, null);
            }

            var flipped = new bool[modules.Count];
            int count = 0;
            string required = entrance;
            for (int i = 0; i < flipped.Length; i++)
            {
                var module = modules[i];
                // If both sides match, flipping cannot change the next connector.
                if (module.Left == required)
                    required = module.Right;
                else if (module.CanFlip && module.Right == required)
                {
                    flipped[i] = true;
                    count++; // At most one flip per array element.
                    required = module.Left;
                }
                else
                    return (verdict, Outcome.Impossible, null);
            }

            if (required != exit)
                return (verdict, Outcome.Impossible, null);
            return (verdict, Outcome.Solved, new Plan(count, flipped));
        }
    }
}
