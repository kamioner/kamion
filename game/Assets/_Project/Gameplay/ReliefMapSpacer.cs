using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class ReliefMapSpacer
    {
        public enum Outcome { NotEvaluated, InvalidData, MissingSize, InsufficientSpace, Fits }

        // Frame IDs follow plate order, including the frame directly under the lid.
        public static (CargoFit.Verdict Verdict, Outcome Status, long? HeightMm,
            IReadOnlyList<string> FrameIds) Plan(CargoFit.Feature? declared,
            IReadOnlyList<(string Id, int BaseMm, int ReliefMm)> plates,
            IReadOnlyList<(string Id, int HeightMm)> frames, int clearanceMm, int insideMm)
        {
            var verdict = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (verdict != CargoFit.Verdict.Compatible)
                return (verdict, Outcome.NotEvaluated, null, Array.Empty<string>());

            var invalid = (verdict, Outcome.InvalidData, (long?)null, Array.Empty<string>());
            if (plates == null || plates.Count == 0 || frames == null ||
                clearanceMm < 0 || insideMm <= 0)
                return invalid;

            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var plate in plates)
                if (string.IsNullOrWhiteSpace(plate.Id) || !ids.Add(plate.Id) ||
                    plate.BaseMm <= 0 || plate.ReliefMm < 0)
                    return invalid;

            ids.Clear();
            foreach (var frame in frames)
                if (string.IsNullOrWhiteSpace(frame.Id) || !ids.Add(frame.Id) || frame.HeightMm <= 0)
                    return invalid;

            var selected = new string[plates.Count];
            // At most int.MaxValue pairs of positive Int32 dimensions fit in Int64.
            long total = 0;
            for (int i = 0; i < plates.Count; i++)
            {
                var plate = plates[i];
                long minimum = (long)plate.ReliefMm + clearanceMm;
                int best = -1;
                for (int j = 0; j < frames.Count; j++)
                {
                    var candidate = frames[j];
                    if (candidate.HeightMm < minimum) continue;
                    if (best < 0 || candidate.HeightMm < frames[best].HeightMm ||
                        (candidate.HeightMm == frames[best].HeightMm &&
                         string.CompareOrdinal(candidate.Id, frames[best].Id) < 0))
                        best = j;
                }

                if (best < 0)
                    return (verdict, Outcome.MissingSize, null, Array.Empty<string>());

                selected[i] = frames[best].Id;
                total += (long)plate.BaseMm + frames[best].HeightMm;
            }

            return (verdict, total <= insideMm ? Outcome.Fits : Outcome.InsufficientSpace,
                total, Array.AsReadOnly(selected));
        }
    }
}
