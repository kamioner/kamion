using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class RailTrace
    {
        public enum Stage { Accepted = 1, Loaded, Departed, Arrived, Unloaded }
        public enum Outcome { MissingDeclaration, Incompatible, MissingEvents, InvalidInput, NoConfirmation, Gap, Confirmed }

        public readonly struct Event
        {
            public readonly int Number;
            public readonly string Id;
            public readonly Stage Stage;
            public readonly long Minute;

            public Event(int number, string id, Stage stage, long minute)
            {
                Number = number;
                Id = id;
                Stage = stage;
                Minute = minute;
            }
        }

        // One journey. Numbers 1..5 identify successive stages, independent of delivery order.
        public static (Outcome Status, Event? Last) Replay(
            CargoFit.Feature? declared, IEnumerable<Event> events)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status == CargoFit.Verdict.Unknown) return (Outcome.MissingDeclaration, null);
            if (fit.Status != CargoFit.Verdict.Compatible) return (Outcome.Incompatible, null);
            if (events == null) return (Outcome.MissingEvents, null);

            var slots = new Event?[(int)Stage.Unloaded + 1];
            var ids = new Dictionary<string, int>(StringComparer.Ordinal);
            foreach (var item in events)
            {
                if (item.Number < 1 || item.Number >= slots.Length || item.Number != (int)item.Stage ||
                    item.Minute < 0 || string.IsNullOrWhiteSpace(item.Id))
                    return (Outcome.InvalidInput, null);

                if (ids.TryGetValue(item.Id, out int number) && number != item.Number)
                    return (Outcome.InvalidInput, null);
                ids[item.Id] = item.Number;

                if (slots[item.Number] is Event previous)
                {
                    if (previous.Minute != item.Minute) return (Outcome.InvalidInput, null);
                    if (string.CompareOrdinal(previous.Id, item.Id) <= 0) continue;
                }
                slots[item.Number] = item;
            }

            Event? last = null;
            long previousMinute = 0;
            bool missing = false;
            bool gap = false;
            for (int i = 1; i < slots.Length; i++)
            {
                if (!(slots[i] is Event item))
                {
                    missing = true;
                    continue;
                }
                // Validate the suffix too, but never advance past a missing event.
                if (item.Minute < previousMinute) return (Outcome.InvalidInput, null);
                previousMinute = item.Minute;
                if (missing) gap = true;
                else last = item;
            }

            if (gap) return (Outcome.Gap, last);
            return (last.HasValue ? Outcome.Confirmed : Outcome.NoConfirmation, last);
        }
    }
}
