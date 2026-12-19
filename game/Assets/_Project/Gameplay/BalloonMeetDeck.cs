using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class BalloonMeetDeck
    {
        public readonly struct Blocker
        {
            public int Row { get; }
            public int Depth { get; }
            public string TeamId { get; }

            internal Blocker(int row, int depth, string teamId)
            {
                Row = row;
                Depth = depth;
                TeamId = teamId;
            }
        }

        // Each position defines one pallet by owner. Both indices start at zero, depth 0 at the door.
        // An absent team needs no moves. Null Blockers means CargoFit prevented planning.
        public static (CargoFit.Verdict Status, IReadOnlyList<Blocker> Blockers) Plan(
            CargoFit.Feature? declared, string teamId, IReadOnlyList<IReadOnlyList<string>> rows)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (status != CargoFit.Verdict.Compatible) return (status, null);

            if (rows == null) throw new ArgumentNullException(nameof(rows));
            ValidateId(teamId, nameof(teamId));

            var blockers = new List<Blocker>();
            for (int r = 0; r < rows.Count; r++)
            {
                var row = rows[r] ?? throw new ArgumentException("Missing row.", nameof(rows));
                int last = -1;
                for (int d = 0; d < row.Count; d++)
                {
                    ValidateId(row[d], nameof(rows));
                    if (string.Equals(row[d], teamId, StringComparison.Ordinal)) last = d;
                }

                // Only the prefix before the deepest requested pallet must be cleared.
                for (int d = 0; d < last; d++)
                {
                    if (string.Equals(row[d], teamId, StringComparison.Ordinal)) continue;
                    if (blockers.Count == int.MaxValue) throw new OverflowException();
                    blockers.Add(new Blocker(r, d, row[d]));
                }
            }
            return (status, blockers.AsReadOnly());
        }

        private static void ValidateId(string id, string parameter)
        {
            if (string.IsNullOrWhiteSpace(id) || id != id.Trim())
                throw new ArgumentException("Expected a non-empty, trimmed team ID.", parameter);
        }
    }
}
