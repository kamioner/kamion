using System;

namespace Game.Gameplay
{
    public static class BilliardRoomClearance
    {
        public readonly struct Request
        {
            public readonly string RoomId;
            public readonly int RoomXmm, RoomYmm, TableXmm, TableYmm, CueSpaceMm;

            public Request(string roomId, int roomXmm, int roomYmm,
                int tableXmm, int tableYmm, int cueSpaceMm)
            {
                RoomId = roomId;
                RoomXmm = roomXmm;
                RoomYmm = roomYmm;
                TableXmm = tableXmm;
                TableYmm = tableYmm;
                CueSpaceMm = cueSpaceMm;
            }
        }

        // Total extra room length per axis, without rounding half-millimetres at the centre.
        public readonly struct Shortfall
        {
            public readonly long MissingXmm, MissingYmm;
            public bool Fits => MissingXmm == 0 && MissingYmm == 0;

            internal Shortfall(Request room, int tableXmm, int tableYmm)
            {
                long bothSides = 2L * room.CueSpaceMm;
                MissingXmm = Math.Max(0L, tableXmm + bothSides - room.RoomXmm);
                MissingYmm = Math.Max(0L, tableYmm + bothSides - room.RoomYmm);
            }
        }

        public readonly struct Assessment
        {
            public readonly string RoomId;
            public readonly Shortfall Original, Rotated;
            public bool Fits => Original.Fits || Rotated.Fits;

            internal Assessment(Request request)
            {
                RoomId = request.RoomId;
                Original = new Shortfall(request, request.TableXmm, request.TableYmm);
                Rotated = new Shortfall(request, request.TableYmm, request.TableXmm);
            }
        }

        public static (CargoFit.Verdict Status, Assessment? Layout) Check(
            Request request, CargoFit.Feature? declared)
        {
            var cargo = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (cargo.Status != CargoFit.Verdict.Compatible)
                return (cargo.Status, null);

            if (string.IsNullOrWhiteSpace(request.RoomId))
                throw new ArgumentException("Room ID is required.", nameof(request));
            if (request.RoomXmm <= 0 || request.RoomYmm <= 0 ||
                request.TableXmm <= 0 || request.TableYmm <= 0 || request.CueSpaceMm <= 0)
                throw new ArgumentOutOfRangeException(nameof(request), "Dimensions and cue space must be positive.");

            return (cargo.Status, new Assessment(request));
        }
    }
}
