using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class CycleStageRadioPool
    {
        public readonly struct Shift
        {
            public readonly string Id;
            public readonly long StartMinute;
            public readonly long EndMinute;

            public Shift(string id, long startMinute, long endMinute)
            {
                Id = id;
                StartMinute = startMinute;
                EndMinute = endMinute;
            }
        }

        public readonly struct Decision
        {
            public readonly Shift Shift;
            public readonly string RadioId;
            public readonly long? ReadyMinute;
            public bool Skipped => RadioId == null;

            internal Decision(Shift shift, string radioId, long? readyMinute)
            {
                Shift = shift;
                RadioId = radioId;
                ReadyMinute = readyMinute;
            }
        }

        // A null plan means transport was not cleared. An empty pool skips every shift.
        public static (CargoFit.Verdict Status, IReadOnlyList<Decision> Plan) Schedule(
            CargoFit.Feature? declared, IReadOnlyList<string> radioIds,
            IReadOnlyList<Shift> shifts, long chargeMinutes)
        {
            var verdict = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (verdict != CargoFit.Verdict.Compatible) return (verdict, null);

            if (radioIds == null) throw new ArgumentNullException(nameof(radioIds));
            if (shifts == null) throw new ArgumentNullException(nameof(shifts));
            if (chargeMinutes < 0) throw new ArgumentOutOfRangeException(nameof(chargeMinutes));

            var free = new SortedSet<string>(StringComparer.Ordinal);
            foreach (string id in radioIds)
                if (string.IsNullOrWhiteSpace(id) || !free.Add(id))
                    throw new ArgumentException("Expected unique nonblank radio IDs.", nameof(radioIds));

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var ordered = new List<Shift>(shifts);
            foreach (var shift in ordered)
            {
                if (string.IsNullOrWhiteSpace(shift.Id) || !ids.Add(shift.Id))
                    throw new ArgumentException("Expected unique nonblank shift IDs.", nameof(shifts));
                if (shift.StartMinute < 0 || shift.EndMinute <= shift.StartMinute ||
                    shift.EndMinute > long.MaxValue - chargeMinutes)
                    throw new ArgumentOutOfRangeException(nameof(shifts));
            }
            ordered.Sort((a, b) =>
            {
                int time = a.StartMinute.CompareTo(b.StartMinute);
                return time != 0 ? time : string.CompareOrdinal(a.Id, b.Id);
            });

            var busy = new SortedSet<(long Ready, string Id)>(
                Comparer<(long Ready, string Id)>.Create((a, b) =>
                {
                    int time = a.Ready.CompareTo(b.Ready);
                    return time != 0 ? time : string.CompareOrdinal(a.Id, b.Id);
                }));
            var plan = new List<Decision>(ordered.Count);
            foreach (var shift in ordered)
            {
                // Release all ties before selecting the lowest free ID.
                while (busy.Count > 0 && busy.Min.Ready <= shift.StartMinute)
                {
                    var released = busy.Min;
                    busy.Remove(released);
                    free.Add(released.Id);
                }
                if (free.Count == 0)
                {
                    plan.Add(new Decision(shift, null, null));
                    continue;
                }

                string radio = free.Min;
                free.Remove(radio);
                long ready = checked(shift.EndMinute + chargeMinutes);
                busy.Add((ready, radio));
                plan.Add(new Decision(shift, radio, ready));
            }
            return (verdict, plan.AsReadOnly());
        }
    }
}
