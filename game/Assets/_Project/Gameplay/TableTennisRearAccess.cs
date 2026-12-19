using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    // B-9709: rear access to pallet stands. Halls come in a given order, each with
    // stands; each stand has rows listed from the door inward and the rows are
    // independent — only pallets closer to the door in the same row block a target.
    // For every stand with deliveries the plan lists the pallets to take out
    // temporarily (a shared obstacle is counted once per stand), the delivered
    // pallets (removed for good), and the restore order of the rest (the original
    // storage order). Masses are in grams.
    public static class TableTennisRearAccess
    {
        public enum Outcome { FitBlocked, InvalidData, NoSolution, Planned }

        public readonly struct Pallet
        {
            public readonly string Id;
            public readonly long MassG;

            public Pallet(string id, long massG)
            {
                Id = id;
                MassG = massG;
            }
        }

        // Index 0 is the outermost pallet, at the door.
        public readonly struct Row
        {
            public readonly string Id;
            public readonly IReadOnlyList<Pallet> FromDoor;

            public Row(string id, params Pallet[] fromDoor) => (Id, FromDoor) = (id, fromDoor);
        }

        public readonly struct Stand
        {
            public readonly string Id;
            public readonly IReadOnlyList<Row> Rows;

            public Stand(string id, params Row[] rows) => (Id, Rows) = (id, rows);
        }

        public readonly struct Hall
        {
            public readonly string Id;
            public readonly IReadOnlyList<Stand> Stands;

            public Hall(string id, params Stand[] stands) => (Id, Stands) = (id, stands);
        }

        // Ordered event stream; each event pulls one pallet out of the storage.
        public readonly struct Delivery
        {
            public readonly string PalletId;

            public Delivery(string palletId) => PalletId = palletId;
        }

        public sealed class StandPlan
        {
            public string HallId { get; }
            public string StandId { get; }
            // Delivery targets in event order.
            public IReadOnlyList<string> DeliverIds { get; }
            // Temporary removals: first requiring event first, remaining ties by ordinal ID.
            public IReadOnlyList<string> RemoveIds { get; }
            // The removed pallets in original storage order, to be stacked back.
            public IReadOnlyList<string> RestoreIds { get; }
            public long RemoveMassG { get; }

            internal StandPlan(string hallId, string standId, List<string> deliver,
                List<string> remove, List<string> restore, long removeMassG)
            {
                HallId = hallId;
                StandId = standId;
                DeliverIds = deliver.AsReadOnly();
                RemoveIds = remove.AsReadOnly();
                RestoreIds = restore.AsReadOnly();
                RemoveMassG = removeMassG;
            }
        }

        public sealed class Result
        {
            // Stands with at least one delivery, in hall order then stand order.
            public IReadOnlyList<StandPlan> Stands { get; }

            internal Result(List<StandPlan> stands) => Stands = stands.AsReadOnly();
        }

        private readonly struct Location
        {
            public readonly int Hall, Stand, Row, Index;
            public readonly long MassG;

            public Location(int hall, int stand, int row, int index, long massG) =>
                (Hall, Stand, Row, Index, MassG) = (hall, stand, row, index, massG);
        }

        private sealed class StandBuild
        {
            public readonly List<string> Deliver = new List<string>();
            public readonly HashSet<string> Remove = new HashSet<string>(StringComparer.Ordinal);
            public readonly Dictionary<string, int> FirstEvent = new Dictionary<string, int>(StringComparer.Ordinal);
        }

        // A non-compatible declaration returns the verdict without a result. Invalid
        // data and infeasible deliveries both carry no result but differ in Status.
        // The input is never modified.
        public static (CargoFit.Verdict Fit, Outcome Status, Result Result) Plan(
            CargoFit.Feature? declared, IReadOnlyList<Hall> halls, IReadOnlyList<Delivery> deliveries)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return (fit, Outcome.FitBlocked, null);

            if (halls == null || deliveries == null)
                return (fit, Outcome.InvalidData, null);

            // Validate the storage and index every pallet. IDs are ordinal and unique;
            // masses are non-negative and their total must not overflow.
            var hallIds = new HashSet<string>(StringComparer.Ordinal);
            var pallets = new Dictionary<string, Location>(StringComparer.Ordinal);
            long totalPallets = 0;
            long totalMassG = 0;
            for (int h = 0; h < halls.Count; h++)
            {
                Hall hall = halls[h];
                if (string.IsNullOrWhiteSpace(hall.Id) || !hallIds.Add(hall.Id) || hall.Stands == null)
                    return (fit, Outcome.InvalidData, null);

                var standIds = new HashSet<string>(StringComparer.Ordinal);
                for (int s = 0; s < hall.Stands.Count; s++)
                {
                    Stand stand = hall.Stands[s];
                    if (string.IsNullOrWhiteSpace(stand.Id) || !standIds.Add(stand.Id) || stand.Rows == null)
                        return (fit, Outcome.InvalidData, null);

                    var rowIds = new HashSet<string>(StringComparer.Ordinal);
                    for (int r = 0; r < stand.Rows.Count; r++)
                    {
                        Row row = stand.Rows[r];
                        if (string.IsNullOrWhiteSpace(row.Id) || !rowIds.Add(row.Id) || row.FromDoor == null)
                            return (fit, Outcome.InvalidData, null);

                        for (int i = 0; i < row.FromDoor.Count; i++)
                        {
                            Pallet pallet = row.FromDoor[i];
                            if (string.IsNullOrWhiteSpace(pallet.Id) || pallet.MassG < 0 ||
                                pallets.ContainsKey(pallet.Id))
                                return (fit, Outcome.InvalidData, null);
                            if (++totalPallets > int.MaxValue || pallet.MassG > long.MaxValue - totalMassG)
                                return (fit, Outcome.InvalidData, null);

                            pallets.Add(pallet.Id, new Location(h, s, r, i, pallet.MassG));
                            totalMassG += pallet.MassG;
                        }
                    }
                }
            }

            // Deliveries keep their event order. A blank ID is invalid data; an unknown
            // or already delivered pallet reference is infeasible, not malformed.
            var delivered = new HashSet<string>(StringComparer.Ordinal);
            var events = new List<KeyValuePair<string, Location>>(deliveries.Count);
            for (int e = 0; e < deliveries.Count; e++)
            {
                string id = deliveries[e].PalletId;
                if (string.IsNullOrWhiteSpace(id))
                    return (fit, Outcome.InvalidData, null);
                if (!pallets.TryGetValue(id, out Location location) || !delivered.Add(id))
                    return (fit, Outcome.NoSolution, null);
                events.Add(new KeyValuePair<string, Location>(id, location));
            }

            // Group the events by stand. Every pallet in front of a target in the same
            // row blocks it; a blocker that is itself delivered is removed for good and
            // never enters the temporary list. A shared obstacle is added once per stand.
            var builds = new Dictionary<(int Hall, int Stand), StandBuild>();
            for (int e = 0; e < events.Count; e++)
            {
                var key = (events[e].Value.Hall, events[e].Value.Stand);
                if (!builds.TryGetValue(key, out StandBuild build))
                {
                    build = new StandBuild();
                    builds.Add(key, build);
                }

                Location location = events[e].Value;
                build.Deliver.Add(events[e].Key);
                var fromDoor = halls[location.Hall].Stands[location.Stand].Rows[location.Row].FromDoor;
                for (int i = 0; i < location.Index; i++)
                {
                    string blockerId = fromDoor[i].Id;
                    if (delivered.Contains(blockerId)) continue;
                    if (build.Remove.Add(blockerId)) build.FirstEvent.Add(blockerId, e);
                }
            }

            // Emit the stands in hall order, then stand order.
            var standPlans = new List<StandPlan>(builds.Count);
            for (int h = 0; h < halls.Count; h++)
            {
                Hall hall = halls[h];
                for (int s = 0; s < hall.Stands.Count; s++)
                {
                    if (!builds.TryGetValue((h, s), out StandBuild build)) continue;

                    var remove = new List<string>(build.Remove);
                    remove.Sort((a, b) =>
                    {
                        int byEvent = build.FirstEvent[a].CompareTo(build.FirstEvent[b]);
                        return byEvent != 0 ? byEvent : string.CompareOrdinal(a, b);
                    });

                    // Restore in the original storage order: rows in order, from the door.
                    Stand stand = hall.Stands[s];
                    var restore = new List<string>(remove.Count);
                    long removeMassG = 0;
                    for (int r = 0; r < stand.Rows.Count; r++)
                    {
                        var fromDoor = stand.Rows[r].FromDoor;
                        for (int i = 0; i < fromDoor.Count; i++)
                        {
                            string id = fromDoor[i].Id;
                            if (!build.Remove.Contains(id)) continue;
                            restore.Add(id);
                            long massG = pallets[id].MassG;
                            if (massG > long.MaxValue - removeMassG)
                                return (fit, Outcome.InvalidData, null);
                            removeMassG += massG;
                        }
                    }

                    standPlans.Add(new StandPlan(hall.Id, stand.Id, build.Deliver, remove, restore, removeMassG));
                }
            }

            return (fit, Outcome.Planned, new Result(standPlans));
        }
    }
}
