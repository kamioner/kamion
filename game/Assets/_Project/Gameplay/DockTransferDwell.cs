using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class DockTransferDwell
    {
        public readonly struct Stay
        {
            public readonly string Id;
            public readonly long ReceivedMinute;
            public readonly long? ReleasedMinute;
            public readonly long LimitMinutes;

            public Stay(string id, long receivedMinute, long? releasedMinute, long limitMinutes)
            {
                Id = id;
                ReceivedMinute = receivedMinute;
                ReleasedMinute = releasedMinute;
                LimitMinutes = limitMinutes;
            }
        }

        public readonly struct Overrun
        {
            public readonly string Id;
            public readonly long DwellMinutes;
            public readonly long ExcessMinutes;
            public readonly bool IsClosed;

            internal Overrun(Stay stay, long dwellMinutes, bool isClosed)
            {
                Id = stay.Id;
                DwellMinutes = dwellMinutes;
                ExcessMinutes = checked(dwellMinutes - stay.LimitMinutes);
                IsClosed = isClosed;
            }
        }

        // One stay per batch ID. Only a compatible declaration requires valid stay data.
        public static (CargoFit.Verdict Status, IReadOnlyList<Overrun> Overruns) Evaluate(
            CargoFit.Feature? declared, long observationMinute, IEnumerable<Stay> stays)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (status != CargoFit.Verdict.Compatible)
                return (status, Array.Empty<Overrun>());

            if (observationMinute < 0) throw new ArgumentOutOfRangeException(nameof(observationMinute));
            if (stays == null) throw new ArgumentNullException(nameof(stays));

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var results = new List<Overrun>();
            foreach (var stay in stays)
            {
                if (string.IsNullOrWhiteSpace(stay.Id) || !ids.Add(stay.Id))
                    throw new ArgumentException("Expected a nonblank, unique batch ID.", nameof(stays));
                if (stay.ReceivedMinute < 0 || stay.ReleasedMinute < stay.ReceivedMinute || stay.LimitMinutes < 0)
                    throw new ArgumentException("Invalid stay interval or limit.", nameof(stays));
                if (stay.ReceivedMinute > observationMinute) continue;

                bool closed = stay.ReleasedMinute <= observationMinute;
                long end = closed ? stay.ReleasedMinute.Value : observationMinute;
                // Subtract ordered, nonnegative minutes to avoid overflowing receipt + limit.
                long dwell = checked(end - stay.ReceivedMinute);
                if (dwell > stay.LimitMinutes)
                    results.Add(new Overrun(stay, dwell, closed));
            }

            results.Sort((a, b) =>
            {
                int order = b.ExcessMinutes.CompareTo(a.ExcessMinutes);
                return order != 0 ? order : StringComparer.Ordinal.Compare(a.Id, b.Id);
            });
            return (status, results.AsReadOnly());
        }
    }
}
