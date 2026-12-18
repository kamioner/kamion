using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class RinkMats
    {
        public enum Status { Unknown, Incompatible, InvalidData, Shortage, Complete }

        // A roll, a requested strip or a remainder, all at the batch width.
        public readonly struct Length
        {
            public readonly string Id;
            public readonly long Mm;

            public Length(string id, long mm)
            {
                Id = id;
                Mm = mm;
            }
        }

        public readonly struct Cut
        {
            public readonly Length Strip;
            public readonly string RollId;

            internal Cut(Length strip, string rollId)
            {
                Strip = strip;
                RollId = rollId;
            }
        }

        public sealed class Result
        {
            public readonly Status State;
            public readonly Length? FirstMissing;
            public readonly IReadOnlyList<Cut> Cuts;
            public readonly IReadOnlyList<Length> Remainders;

            internal Result(Status state, Length? missing = null,
                Cut[] cuts = null, Length[] remainders = null)
            {
                State = state;
                FirstMissing = missing;
                Cuts = Array.AsReadOnly(cuts ?? Array.Empty<Cut>());
                Remainders = Array.AsReadOnly(remainders ?? Array.Empty<Length>());
            }
        }

        // Only a complete plan exposes cuts. Zero remainders identify exhausted rolls.
        public static Result Plan(CargoFit.Feature? declared, long widthMm,
            IReadOnlyList<Length> rolls, IReadOnlyList<Length> order)
        {
            var verdict = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (verdict == CargoFit.Verdict.Unknown) return new Result(Status.Unknown);
            if (verdict == CargoFit.Verdict.Incompatible) return new Result(Status.Incompatible);
            if (widthMm <= 0 || !Valid(rolls) || !Valid(order))
                return new Result(Status.InvalidData);

            var left = new List<Length>(rolls);
            left.Sort((a, b) => string.CompareOrdinal(a.Id, b.Id));
            var cuts = new Cut[order.Count];
            for (int i = 0; i < order.Count; i++)
            {
                Length strip = order[i];
                int best = -1;
                for (int j = 0; j < left.Count; j++)
                {
                    if (left[j].Mm >= strip.Mm && (best < 0 || left[j].Mm < left[best].Mm))
                        best = j;
                }

                if (best < 0) return new Result(Status.Shortage, strip);
                Length roll = left[best];
                cuts[i] = new Cut(strip, roll.Id);
                // No totals or areas needed. The fit check bounds subtraction to [0, roll.Mm].
                left[best] = new Length(roll.Id, checked(roll.Mm - strip.Mm));
            }
            return new Result(Status.Complete, cuts: cuts, remainders: left.ToArray());
        }

        private static bool Valid(IReadOnlyList<Length> items)
        {
            if (items == null) return false;
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (Length item in items)
                if (item.Mm <= 0 || string.IsNullOrWhiteSpace(item.Id) || !ids.Add(item.Id))
                    return false;
            return true;
        }
    }
}
