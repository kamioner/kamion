using System.Globalization;
using Game.Core.Settings;

namespace Game.Core
{
    public static class SaveVersionGate
    {
        public enum Result { Invalid, Missing, Future, Unsupported, Allowed }

        // Check the literal before deserialization can default or round a version.
        public static Result Check(string json, int supported)
        {
            var fields = UserJson.ReadRawObjectOrNull(json);
            if (fields == null || supported < 1) return Result.Invalid;
            if (!fields.TryGetValue("version", out var value)) return Result.Missing;
            if (!(value is string token) || !int.TryParse(token, NumberStyles.None,
                CultureInfo.InvariantCulture, out int version)) return Result.Invalid;
            if (version > supported) return Result.Future;
            return version == supported ? Result.Allowed : Result.Unsupported;
        }
    }
}
