using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public sealed class BackhaulDepartureSlack
    {
        public IReadOnlyList<(string OfferId, double Seconds)> Slacks { get; }
        public (string OfferId, double Seconds)? MostUrgent { get; }
        public IReadOnlyList<string> LateIds { get; }
        public IReadOnlyList<string> UnknownIds { get; }

        /// <summary>
        /// Deadlines and now share a continuous simulation clock. Find defines order
        /// and availability. Missing or invalid timing leaves an available ID unknown.
        /// </summary>
        public BackhaulDepartureSlack(BackhaulIndex index, string deliveryCompanyId, string baseCompanyId,
            double nowSeconds, IEnumerable<(string OfferId, double DeadlineSeconds, double TravelSeconds)> timings)
        {
            if (index == null) throw new ArgumentNullException(nameof(index));
            if (timings == null) throw new ArgumentNullException(nameof(timings));
            if (!Finite(nowSeconds)) throw new ArgumentOutOfRangeException(nameof(nowSeconds));

            var byId = new Dictionary<string, (double Deadline, double Travel)>(StringComparer.Ordinal);
            foreach (var timing in timings)
                byId.Add(timing.OfferId, (timing.DeadlineSeconds, timing.TravelSeconds));

            var slacks = new List<(string, double)>();
            var late = new List<string>();
            var unknown = new List<string>();
            foreach (var id in index.Find(deliveryCompanyId, baseCompanyId))
            {
                if (!byId.TryGetValue(id, out var time) || time.Travel < 0)
                {
                    unknown.Add(id);
                    continue;
                }

                double seconds = time.Deadline - nowSeconds - time.Travel;
                if (!Finite(seconds))
                {
                    unknown.Add(id);
                    continue;
                }

                slacks.Add((id, seconds));
                if (seconds < 0) late.Add(id);
                else if (!MostUrgent.HasValue || seconds < MostUrgent.Value.Seconds)
                    MostUrgent = (id, seconds);
            }

            Slacks = slacks.AsReadOnly();
            LateIds = late.AsReadOnly();
            UnknownIds = unknown.AsReadOnly();
        }

        static bool Finite(double value) => !double.IsNaN(value) && !double.IsInfinity(value);
    }
}
