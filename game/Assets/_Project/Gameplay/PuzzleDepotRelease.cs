using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class PuzzleDepotRelease
    {
        public readonly struct Pallet
        {
            public readonly string Id;
            public readonly long Arrival, EmbargoUntil, ServiceMinutes;

            public Pallet(string id, long arrival, long embargoUntil, long serviceMinutes)
            {
                Id = id;
                Arrival = arrival;
                EmbargoUntil = embargoUntil;
                ServiceMinutes = serviceMinutes;
            }
        }

        public readonly struct Window
        {
            public readonly string Id;
            public readonly long Open, Close;

            public Window(string id, long open, long close)
            {
                Id = id;
                Open = open;
                Close = close;
            }
        }

        public readonly struct Unload
        {
            public readonly string WindowId;
            public readonly long Start, End;

            internal Unload(string windowId, long start, long end)
            {
                WindowId = windowId;
                Start = start;
                End = end;
            }
        }

        // One store, continuous simulation minutes. Invalid definitions throw.
        // A null plan means the vehicle failed the gate. A null slot means no fit.
        public static (CargoFit.Verdict Status, IReadOnlyDictionary<string, Unload?> Plan) Evaluate(
            CargoFit.Feature? declared, IEnumerable<Pallet> pallets, IEnumerable<Window> windows)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (fit.Status, null);

            if (pallets == null) throw new ArgumentNullException(nameof(pallets));
            if (windows == null) throw new ArgumentNullException(nameof(windows));

            var slots = new List<Window>();
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var window in windows)
            {
                if (string.IsNullOrWhiteSpace(window.Id) || !ids.Add(window.Id) ||
                    window.Open < 0 || window.Close <= window.Open)
                    throw new ArgumentException("Invalid or duplicate window.", nameof(windows));
                slots.Add(window);
            }

            var plan = new SortedDictionary<string, Unload?>(StringComparer.Ordinal);
            foreach (var pallet in pallets)
            {
                if (string.IsNullOrWhiteSpace(pallet.Id) || plan.ContainsKey(pallet.Id) ||
                    pallet.Arrival < 0 || pallet.EmbargoUntil < 0 || pallet.ServiceMinutes <= 0)
                    throw new ArgumentException("Invalid or duplicate pallet.", nameof(pallets));

                long ready = Math.Max(pallet.Arrival, pallet.EmbargoUntil);
                Unload? best = null;
                foreach (var slot in slots)
                {
                    long start = Math.Max(ready, slot.Open);
                    // Compare remaining time before adding, even at long.MaxValue.
                    if (slot.Close - start < pallet.ServiceMinutes) continue;
                    if (!best.HasValue || start < best.Value.Start ||
                        (start == best.Value.Start && string.CompareOrdinal(slot.Id, best.Value.WindowId) < 0))
                        best = new Unload(slot.Id, start, checked(start + pallet.ServiceMinutes));
                }
                plan.Add(pallet.Id, best);
            }
            return (fit.Status, plan);
        }
    }
}
