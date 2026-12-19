using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class GlazingRackGate
    {
        public readonly struct Gate
        {
            public readonly string Id;
            public readonly int WidthMm;
            public readonly int HeightMm;

            public Gate(string id, int widthMm, int heightMm)
            {
                Id = id;
                WidthMm = widthMm;
                HeightMm = heightMm;
            }
        }

        public enum Status { InvalidInput, Clear, Blocked }

        public readonly struct Result
        {
            public readonly Status State;
            public readonly string GateId;
            public readonly long MissingWidthMm;
            public readonly long MissingHeightMm;

            internal Result(Status state, string gateId, long missingWidthMm, long missingHeightMm)
            {
                State = state;
                GateId = gateId;
                MissingWidthMm = missingWidthMm;
                MissingHeightMm = missingHeightMm;
            }
        }

        /// <summary>
        /// Kolejność bram odpowiada trasie. Luz boczny dotyczy każdej strony.
        /// Błąd danych w dowolnym miejscu trasy unieważnia wynik.
        /// </summary>
        public static Result Check(IReadOnlyList<Gate> route, int loadWidthMm, int loadHeightMm,
            int sideClearanceMm, int topClearanceMm)
        {
            if (route == null || route.Count == 0 || loadWidthMm <= 0 || loadHeightMm <= 0 ||
                sideClearanceMm < 0 || topClearanceMm < 0)
                return default;

            long requiredWidth = loadWidthMm + 2L * sideClearanceMm;
            long requiredHeight = (long)loadHeightMm + topClearanceMm;
            var ids = new HashSet<string>(StringComparer.Ordinal);
            var result = new Result(Status.Clear, null, 0, 0);
            for (int i = 0; i < route.Count; i++)
            {
                Gate gate = route[i];
                if (gate.WidthMm <= 0 || gate.HeightMm <= 0 || string.IsNullOrWhiteSpace(gate.Id) ||
                    gate.Id != gate.Id.Trim() || !ids.Add(gate.Id))
                    return default;

                if (result.State == Status.Blocked)
                    continue;

                long widthGap = Math.Max(0L, requiredWidth - gate.WidthMm);
                long heightGap = Math.Max(0L, requiredHeight - gate.HeightMm);
                if (widthGap > 0 || heightGap > 0)
                    result = new Result(Status.Blocked, gate.Id, widthGap, heightGap);
            }
            return result;
        }
    }
}
