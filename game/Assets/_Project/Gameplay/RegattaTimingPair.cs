using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class RegattaTimingPair
    {
        public readonly struct Device
        {
            public readonly string Id;
            public readonly string Channel;

            public Device(string id, string channel)
            {
                Id = id;
                Channel = channel;
            }
        }

        public sealed class Result
        {
            public IReadOnlyList<(Device Transmitter, Device Receiver)> Pairs { get; }
            public IReadOnlyList<Device> FreeTransmitters { get; }
            public IReadOnlyList<Device> FreeReceivers { get; }
            public bool HasPair => Pairs.Count != 0;

            internal Result(List<(Device, Device)> pairs, List<Device> transmitters, List<Device> receivers)
            {
                Pairs = pairs.AsReadOnly();
                FreeTransmitters = transmitters.AsReadOnly();
                FreeReceivers = receivers.AsReadOnly();
            }
        }

        // Invalid inventory throws only after the pallet check. A valid inventory
        // with no shared channel still returns the complete lists of free devices.
        public static (CargoFit.Verdict Verdict, Result Result) Match(
            CargoFit.Feature? declared, IReadOnlyList<Device> transmitters, IReadOnlyList<Device> receivers)
        {
            var verdict = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (verdict != CargoFit.Verdict.Compatible) return (verdict, null);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var tx = SortedCopy(transmitters, ids, nameof(transmitters));
            var rx = SortedCopy(receivers, ids, nameof(receivers));
            var pairs = new List<(Device, Device)>();
            var freeTx = new List<Device>();
            var freeRx = new List<Device>();

            // Both lists are ordered by channel and then ID.
            int i = 0, j = 0;
            while (i < tx.Count && j < rx.Count)
            {
                int order = string.CompareOrdinal(tx[i].Channel, rx[j].Channel);
                if (order < 0) freeTx.Add(tx[i++]);
                else if (order > 0) freeRx.Add(rx[j++]);
                else pairs.Add((tx[i++], rx[j++]));
            }
            while (i < tx.Count) freeTx.Add(tx[i++]);
            while (j < rx.Count) freeRx.Add(rx[j++]);
            return (verdict, new Result(pairs, freeTx, freeRx));
        }

        private static List<Device> SortedCopy(IReadOnlyList<Device> devices, HashSet<string> ids, string name)
        {
            if (devices == null) throw new ArgumentNullException(name);
            var copy = new List<Device>(devices.Count);
            foreach (var device in devices)
            {
                if (string.IsNullOrWhiteSpace(device.Id) || string.IsNullOrWhiteSpace(device.Channel))
                    throw new ArgumentException("Device ID and channel are required.", name);
                if (!ids.Add(device.Id))
                    throw new ArgumentException("Duplicate device ID: " + device.Id, name);
                copy.Add(device);
            }
            copy.Sort((a, b) =>
            {
                int channel = string.CompareOrdinal(a.Channel, b.Channel);
                return channel != 0 ? channel : string.CompareOrdinal(a.Id, b.Id);
            });
            return copy;
        }
    }
}
