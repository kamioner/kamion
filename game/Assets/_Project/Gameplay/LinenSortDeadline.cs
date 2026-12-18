using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Gameplay
{
    /// <summary>Absolute simulation minutes. Each batch has its own trip back and unloading time.</summary>
    public static class LinenSortDeadline
    {
        public readonly struct Batch
        {
            public readonly string Id;
            public readonly long PickupMinute, ReturnMinutes, UnloadMinutes;

            public Batch(string id, long pickupMinute, long returnMinutes, long unloadMinutes)
            {
                Id = id;
                PickupMinute = pickupMinute;
                ReturnMinutes = returnMinutes;
                UnloadMinutes = unloadMinutes;
            }
        }

        public readonly struct Session
        {
            public readonly string Id;
            public readonly long CutoffMinute;

            public Session(string id, long cutoffMinute)
            {
                Id = id;
                CutoffMinute = cutoffMinute;
            }
        }

        public readonly struct Assignment
        {
            public readonly string BatchId;
            public readonly long ReadyMinute;
            public readonly Session? Selected;

            internal Assignment(string batchId, long readyMinute, Session? selected)
            {
                BatchId = batchId;
                ReadyMinute = readyMinute;
                Selected = selected;
            }
        }

        public enum Outcome { NotEvaluated, InvalidData, NoSession, Complete }

        // NoSession retains all rows. A null selection identifies each missed batch.
        public static (CargoFit.Verdict Fit, Outcome Status, IReadOnlyList<Assignment> Assignments)
            Plan(CargoFit.Feature? declared, IReadOnlyList<Batch> batches, IReadOnlyList<Session> sessions)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            var empty = Array.Empty<Assignment>();
            if (fit != CargoFit.Verdict.Compatible)
                return (fit, Outcome.NotEvaluated, empty);
            if (batches == null || sessions == null)
                return (fit, Outcome.InvalidData, empty);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var session in sessions)
                if (string.IsNullOrWhiteSpace(session.Id) || !ids.Add(session.Id) || session.CutoffMinute < 0)
                    return (fit, Outcome.InvalidData, empty);

            ids.Clear();
            var ready = new List<(string Id, long Minute)>(batches.Count);
            foreach (var batch in batches)
            {
                if (string.IsNullOrWhiteSpace(batch.Id) || !ids.Add(batch.Id) ||
                    batch.PickupMinute < 0 || batch.ReturnMinutes < 0 || batch.UnloadMinutes < 0 ||
                    batch.PickupMinute > long.MaxValue - batch.ReturnMinutes - batch.UnloadMinutes)
                    return (fit, Outcome.InvalidData, empty);

                ready.Add((batch.Id, batch.PickupMinute + batch.ReturnMinutes + batch.UnloadMinutes));
            }

            var schedule = sessions.OrderBy(s => s.CutoffMinute)
                .ThenBy(s => s.Id, StringComparer.Ordinal).ToArray();
            var rows = new List<Assignment>(ready.Count);
            int next = 0;
            foreach (var batch in ready.OrderBy(b => b.Minute).ThenBy(b => b.Id, StringComparer.Ordinal))
            {
                // Unlimited capacity: only expired sessions advance the cursor.
                while (next < schedule.Length && schedule[next].CutoffMinute < batch.Minute)
                    next++;

                Session? selected = next < schedule.Length ? schedule[next] : (Session?)null;
                rows.Add(new Assignment(batch.Id, batch.Minute, selected));
            }

            var status = rows.Count > 0 && next == schedule.Length ? Outcome.NoSession : Outcome.Complete;
            return (fit, status, rows.AsReadOnly());
        }
    }
}
