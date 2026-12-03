using System;
using System.Globalization;
using System.Text;

namespace Game.UI
{
    /// <summary>Appends diagnostic values using the runtime's numeric formatting and a reusable text builder.</summary>
    public static class DiagnosticText
    {
        public static StringBuilder AppendNumber(this StringBuilder text, double value, string format, CultureInfo culture, int width = 0)
        {
            Span<char> buffer = stackalloc char[64];
            if (value.TryFormat(buffer, out int length, format, culture))
                return AppendAligned(text, buffer.Slice(0, length), width);
            return AppendAligned(text, value.ToString(format, culture).AsSpan(), width);
        }

        public static StringBuilder AppendNumber(this StringBuilder text, float value, string format, CultureInfo culture, int width = 0)
        {
            Span<char> buffer = stackalloc char[64];
            if (value.TryFormat(buffer, out int length, format, culture))
                return AppendAligned(text, buffer.Slice(0, length), width);
            return AppendAligned(text, value.ToString(format, culture).AsSpan(), width);
        }

        public static StringBuilder AppendNumber(this StringBuilder text, long value, CultureInfo culture = null)
        {
            Span<char> buffer = stackalloc char[32];
            if (value.TryFormat(buffer, out int length, provider: culture))
                return text.Append(buffer.Slice(0, length));
            return text.Append(value.ToString(culture));
        }

        static StringBuilder AppendAligned(StringBuilder text, ReadOnlySpan<char> value, int width)
        {
            if (width > value.Length) text.Append(' ', width - value.Length);
            return text.Append(value);
        }

        // uGUI Text requires a string, so only materialize one when the label changes.
        public static bool ContentEquals(this StringBuilder text, string value)
        {
            if (value == null || text.Length != value.Length) return false;
            for (int i = 0; i < value.Length; i++)
                if (text[i] != value[i]) return false;
            return true;
        }
    }
}
