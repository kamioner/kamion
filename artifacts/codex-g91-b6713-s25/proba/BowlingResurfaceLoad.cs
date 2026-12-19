using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class BowlingResurfaceLoad
    {
        public readonly struct Ball
        {
            public readonly string Id;
            public readonly int PreviousTreatments;
            public readonly long WaitingMinutes;

            public Ball(string id, int previousTreatments, long waitingMinutes)
            {
                Id = id;
                PreviousTreatments = previousTreatments;
                WaitingMinutes = waitingMinutes;
            }
        }

        // Null selection means CargoFit blocked the operation. An empty selection
        // means the course fits but there is no space or no eligible request.
        public static (CargoFit.Verdict Status, IReadOnlyList<string> SelectedIds) Select(
            CargoFit.Feature? declared, IReadOnlyList<Ball> requests, int treatmentLimit, int freeSlots)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (fit.Status, null);

            if (requests == null) throw new ArgumentNullException(nameof(requests));
            if (treatmentLimit < 0) throw new ArgumentOutOfRangeException(nameof(treatmentLimit));
            if (freeSlots < 0) throw new ArgumentOutOfRangeException(nameof(freeSlots));

            var seen = new HashSet<string>(StringComparer.Ordinal);
            var eligible = new List<Ball>();
            foreach (var ball in requests)
            {
                if (string.IsNullOrWhiteSpace(ball.Id) || !seen.Add(ball.Id))
                    throw new ArgumentException("Ball IDs must be nonblank and unique.", nameof(requests));
                if (ball.PreviousTreatments < 0 || ball.WaitingMinutes < 0)
                    throw new ArgumentOutOfRangeException(nameof(requests), "Negative treatment count or wait.");

                if (freeSlots > 0 && ball.PreviousTreatments < treatmentLimit)
                    eligible.Add(ball);
            }

            eligible.Sort((left, right) =>
            {
                int order = right.WaitingMinutes.CompareTo(left.WaitingMinutes);
                return order != 0 ? order : StringComparer.Ordinal.Compare(left.Id, right.Id);
            });

            var ids = new string[Math.Min(freeSlots, eligible.Count)];
            for (int i = 0; i < ids.Length; i++)
                ids[i] = eligible[i].Id;
            return (fit.Status, Array.AsReadOnly(ids));
        }
    }
}
