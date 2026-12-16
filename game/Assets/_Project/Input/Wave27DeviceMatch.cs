using System;
using System.Collections.Generic;

namespace Game.Controls
{
    /// <summary>Resolve a complete snapshot on connect/disconnect. Never writes settings.</summary>
    public static class Wave27DeviceMatch
    {
        public readonly struct Device
        {
            // Only for routing this snapshot's result back to the live input.
            public readonly int RuntimeId;
            public readonly int VendorId, ProductId;
            public readonly string Product;

            public Device(int runtimeId, int vendorId, int productId, string product)
            {
                RuntimeId = runtimeId;
                VendorId = vendorId;
                ProductId = productId;
                Product = product;
            }
        }

        public enum State { Unmatched, NeedsChoice, Matched }

        public readonly struct Result
        {
            public readonly Device Source;
            public readonly State Status;
            // Borrowed read-only references. Both withheld until the match is unique.
            public readonly WheelDeviceProfile Profile;
            public readonly WheelCalibrationRecord Calibration;

            internal Result(Device source, State status, WheelDeviceProfile profile = null,
                WheelCalibrationRecord calibration = null)
            {
                Source = source;
                Status = status;
                Profile = profile;
                Calibration = calibration;
            }
        }

        public static Result[] Resolve(IReadOnlyList<Device> devices, WheelProfileSet profiles,
            WheelSettings settings)
        {
            var results = new Result[devices.Count];
            var candidates = new WheelDeviceProfile[devices.Count];
            // Calibration is keyed by profile, even for different products sharing a fallback.
            var counts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < devices.Count; i++)
            {
                var d = devices[i];
                var profile = profiles?.Find(d.VendorId, d.ProductId, d.Product);
                if (string.IsNullOrWhiteSpace(profile?.id)) continue;
                candidates[i] = profile;
                counts.TryGetValue(profile.id, out int count);
                counts[profile.id] = count + 1;
            }

            for (int i = 0; i < devices.Count; i++)
            {
                var profile = candidates[i];
                if (profile == null)
                    results[i] = new Result(devices[i], State.Unmatched);
                else if (counts[profile.id] > 1)
                    results[i] = new Result(devices[i], State.NeedsChoice);
                else
                    results[i] = new Result(devices[i], State.Matched, profile, settings?.CalibrationFor(profile.id));
            }
            return results;
        }
    }
}
