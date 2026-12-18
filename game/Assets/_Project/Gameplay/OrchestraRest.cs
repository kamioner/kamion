using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class OrchestraRest
    {
        public readonly struct Unload
        {
            public readonly string SectionId, CaseId;
            public readonly int UnloadedMinute, RestMinutes;

            public Unload(string sectionId, string caseId, int unloadedMinute, int restMinutes)
            {
                SectionId = sectionId;
                CaseId = caseId;
                UnloadedMinute = unloadedMinute;
                RestMinutes = restMinutes;
            }
        }

        public readonly struct Section
        {
            public readonly string SectionId, LastCaseId;
            public readonly int ReadyMinute, LateMinutes;

            internal Section(Unload item, int ready, int rehearsal)
            {
                SectionId = item.SectionId;
                LastCaseId = item.CaseId;
                ReadyMinute = ready;
                LateMinutes = Math.Max(0, ready - rehearsal);
            }
        }

        // Continuous simulation minutes. Sections follow first occurrence in the event stream.
        // A blocked trip has no plan. Invalid compatible scenarios throw before returning any result.
        public static (CargoFit.Verdict Status, IReadOnlyList<Section> Plan) Evaluate(
            CargoFit.Feature? declared, int rehearsalMinute, IReadOnlyList<Unload> events)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (status != CargoFit.Verdict.Compatible) return (status, null);
            if (rehearsalMinute < 0) throw new ArgumentOutOfRangeException(nameof(rehearsalMinute));
            if (events == null) throw new ArgumentNullException(nameof(events));
            if (events.Count == 0) throw new ArgumentException("Expected unload events.", nameof(events));

            var cases = new HashSet<string>(StringComparer.Ordinal);
            var positions = new Dictionary<string, int>(StringComparer.Ordinal);
            var plan = new List<Section>();
            foreach (var item in events)
            {
                if (string.IsNullOrWhiteSpace(item.SectionId) || string.IsNullOrWhiteSpace(item.CaseId))
                    throw new ArgumentException("Missing section or case ID.", nameof(events));
                if (!cases.Add(item.CaseId))
                    throw new ArgumentException("Duplicate case ID.", nameof(events));
                if (item.UnloadedMinute < 0 || item.RestMinutes < 0)
                    throw new ArgumentOutOfRangeException(nameof(events));

                int ready = checked(item.UnloadedMinute + item.RestMinutes);
                if (!positions.TryGetValue(item.SectionId, out int index))
                {
                    positions.Add(item.SectionId, plan.Count);
                    plan.Add(new Section(item, ready, rehearsalMinute));
                    continue;
                }

                var current = plan[index];
                if (ready > current.ReadyMinute ||
                    (ready == current.ReadyMinute && string.CompareOrdinal(item.CaseId, current.LastCaseId) < 0))
                    plan[index] = new Section(item, ready, rehearsalMinute);
            }
            return (status, plan.AsReadOnly());
        }
    }
}
