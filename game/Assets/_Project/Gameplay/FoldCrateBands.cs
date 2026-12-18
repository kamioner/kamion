using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class FoldCrateBands
    {
        public enum Direction { Length, Width }

        public readonly struct Bundle
        {
            public readonly string Id;
            public readonly long LengthMm, WidthMm, HeightMm;

            public Bundle(string id, long lengthMm, long widthMm, long heightMm)
            {
                Id = id;
                LengthMm = lengthMm;
                WidthMm = widthMm;
                HeightMm = heightMm;
            }
        }

        public readonly struct Roll
        {
            public readonly string Id;
            public readonly long RemainingMm;

            public Roll(string id, long remainingMm)
            {
                Id = id;
                RemainingMm = remainingMm;
            }
        }

        public readonly struct Cut
        {
            public readonly string BundleId;
            public readonly Direction Axis;
            public readonly long LengthMm;
            public readonly string RollId; // Null only for the first missing cut.

            internal Cut(string bundleId, Direction axis, long lengthMm, string rollId)
            {
                BundleId = bundleId;
                Axis = axis;
                LengthMm = lengthMm;
                RollId = rollId;
            }
        }

        public sealed class Result
        {
            public IReadOnlyList<Roll> Remainders { get; }
            public IReadOnlyList<Cut> Completed { get; }
            public Cut? FirstMissing { get; }

            internal Result(Roll[] rolls, List<Cut> cuts, Cut? missing)
            {
                Remainders = Array.AsReadOnly(rolls);
                Completed = cuts.AsReadOnly();
                FirstMissing = missing;
            }
        }

        // Each bundle needs one lengthwise cut followed by one crosswise cut.
        public static (CargoFit.Verdict Status, Result Operation) Plan(
            CargoFit.Feature? declared, IReadOnlyList<Bundle> bundles,
            IReadOnlyList<Roll> rolls, long overlapMm)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (status != CargoFit.Verdict.Compatible) return (status, null);
            if (bundles == null) throw new ArgumentNullException(nameof(bundles));
            if (rolls == null) throw new ArgumentNullException(nameof(rolls));
            if (overlapMm < 0) throw new ArgumentOutOfRangeException(nameof(overlapMm));

            // Validate even the suffix that a shortage could otherwise hide.
            var ids = new HashSet<string>(StringComparer.Ordinal);
            var requests = new List<Cut>();
            foreach (var b in bundles)
            {
                CheckId(ids, b.Id, nameof(bundles));
                if (b.LengthMm <= 0 || b.WidthMm <= 0 || b.HeightMm <= 0)
                    throw new ArgumentOutOfRangeException(nameof(bundles));
                checked
                {
                    requests.Add(new Cut(b.Id, Direction.Length, 2 * (b.LengthMm + b.HeightMm) + overlapMm, null));
                    requests.Add(new Cut(b.Id, Direction.Width, 2 * (b.WidthMm + b.HeightMm) + overlapMm, null));
                }
            }

            ids.Clear();
            var left = new Roll[rolls.Count];
            for (int i = 0; i < left.Length; i++)
            {
                var roll = rolls[i];
                CheckId(ids, roll.Id, nameof(rolls));
                if (roll.RemainingMm < 0) throw new ArgumentOutOfRangeException(nameof(rolls));
                left[i] = roll;
            }

            var completed = new List<Cut>();
            foreach (var cut in requests)
            {
                int i = 0;
                while (i < left.Length && left[i].RemainingMm < cut.LengthMm) i++;
                if (i == left.Length) return (status, new Result(left, completed, cut));

                var roll = left[i];
                left[i] = new Roll(roll.Id, roll.RemainingMm - cut.LengthMm);
                completed.Add(new Cut(cut.BundleId, cut.Axis, cut.LengthMm, roll.Id));
            }
            return (status, new Result(left, completed, null));
        }

        static void CheckId(HashSet<string> ids, string id, string parameter)
        {
            if (string.IsNullOrWhiteSpace(id) || id != id.Trim() || !ids.Add(id))
                throw new ArgumentException("Expected a unique, nonblank, trimmed ID.", parameter);
        }
    }
}
