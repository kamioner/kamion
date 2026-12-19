using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class LibraryRunHold
    {
        public enum Outcome { NotEvaluated, NoSolution, Success }

        public readonly struct Reservation
        {
            public readonly string Id;
            public readonly long RequestedMinute;

            public Reservation(string id, long requestedMinute)
            {
                Id = id;
                RequestedMinute = requestedMinute;
            }
        }

        // One title per call. The service window is [fromMinute, toMinute): a request
        // at toMinute would finish after the window, so only requests inside the window
        // take part — the last served request may end exactly at the window boundary.
        // Requests outside the window are ignored. Equal priority is broken by ordinal ID.
        // Invalid data throws ArgumentException or a subclass; no copies means NoSolution.
        public static (CargoFit.Verdict Status, Outcome Result, IReadOnlyList<string> Served,
            IReadOnlyList<string> Waiting) Allocate(CargoFit.Feature? declared, int availableCopies,
            long fromMinute, long toMinute, IReadOnlyList<Reservation> reservations)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (status != CargoFit.Verdict.Compatible)
                return (status, Outcome.NotEvaluated, null, null);
            if (reservations == null) throw new ArgumentNullException(nameof(reservations));
            if (availableCopies < 0) throw new ArgumentOutOfRangeException(nameof(availableCopies));
            if (fromMinute < 0 || toMinute <= fromMinute)
                throw new ArgumentOutOfRangeException(nameof(toMinute), "Expected 0 <= fromMinute < toMinute.");

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var eligible = new List<Reservation>();
            foreach (var r in reservations)
            {
                if (string.IsNullOrWhiteSpace(r.Id) || !ids.Add(r.Id))
                    throw new ArgumentException("Missing or duplicate reservation ID.", nameof(reservations));
                if (r.RequestedMinute < 0)
                    throw new ArgumentOutOfRangeException(nameof(reservations), "Negative request minute.");
                if (r.RequestedMinute >= fromMinute && r.RequestedMinute < toMinute)
                    eligible.Add(r);
            }

            // Event order: request minute first, remaining ties by ordinal ID.
            eligible.Sort((a, b) =>
            {
                int order = a.RequestedMinute.CompareTo(b.RequestedMinute);
                return order != 0 ? order : string.CompareOrdinal(a.Id, b.Id);
            });

            int count = Math.Min(availableCopies, eligible.Count);
            var served = new string[count];
            var waiting = new string[eligible.Count - count];
            for (int i = 0; i < count; i++) served[i] = eligible[i].Id;
            for (int i = count; i < eligible.Count; i++) waiting[i - count] = eligible[i].Id;
            return (status, availableCopies == 0 ? Outcome.NoSolution : Outcome.Success,
                served, waiting);
        }
    }
}
