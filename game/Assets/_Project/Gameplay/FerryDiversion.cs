using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class FerryDiversion
    {
        public readonly struct Port
        {
            public readonly string Id;
            public readonly long? Landing, Drive, Open, Close;

            // All times except Drive are absolute simulation minutes.
            public Port(string id, long? landing, long? drive, long? open, long? close)
            {
                Id = id;
                Landing = landing;
                Drive = drive;
                Open = open;
                Close = close;
            }
        }

        public enum State { Unknown, Incompatible, InvalidRange, Overflow, NoOption, Earliest, Partial }

        public readonly struct Result
        {
            public readonly State Status;
            public readonly string PortId;
            public readonly long? UnloadStart;

            internal Result(State status, string portId = null, long? unloadStart = null)
            {
                Status = status;
                PortId = portId;
                UnloadStart = unloadStart;
            }
        }

        public static Result Choose(CargoFit.Feature? required, CargoFit.Feature? declared,
            IReadOnlyList<Port> ports, long? warehouseOpen, long? warehouseClose)
        {
            var fit = CargoFit.Check(required, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return new Result(fit.Status == CargoFit.Verdict.Incompatible
                    ? State.Incompatible : State.Unknown);

            if (warehouseOpen < 0 || warehouseClose < 0 || warehouseOpen >= warehouseClose)
                return new Result(State.InvalidRange);
            if (ports == null || warehouseOpen == null || warehouseClose == null)
                return new Result(State.Unknown);

            string bestId = null;
            long? best = null;
            bool incomplete = false;
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var port in ports)
            {
                if (port.Open < 0 || port.Close < 0 || port.Open >= port.Close ||
                    port.Landing < 0 || port.Drive < 0)
                    return new Result(State.InvalidRange);

                if (port.Landing < port.Open || port.Landing >= port.Close)
                    continue;
                if (port.Open == null || port.Close == null || port.Landing == null ||
                    port.Drive == null || string.IsNullOrWhiteSpace(port.Id))
                {
                    incomplete = true;
                    continue;
                }
                if (!ids.Add(port.Id))
                    return new Result(State.InvalidRange);
                if (port.Drive.Value > long.MaxValue - port.Landing.Value)
                    return new Result(State.Overflow);

                long start = Math.Max(warehouseOpen.Value, port.Landing.Value + port.Drive.Value);
                if (start >= warehouseClose.Value)
                    continue;
                if (best == null || start < best ||
                    (start == best && string.CompareOrdinal(port.Id, bestId) < 0))
                {
                    best = start;
                    bestId = port.Id;
                }
            }

            if (best == null)
                return new Result(incomplete ? State.Unknown : State.NoOption);
            return new Result(incomplete ? State.Partial : State.Earliest, bestId, best);
        }
    }
}
