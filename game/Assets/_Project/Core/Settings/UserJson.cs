using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace Game.Core.Settings
{
    /// <summary>Validates a complete user JSON document before handing it to a permissive engine deserializer.</summary>
    public static class UserJson
    {
        public static Dictionary<string, object> ReadObjectOrNull(string text)
            => ReadObjectOrNull(text, false);

        /// <summary>Reads objects as dictionaries and other values as original JSON literals.</summary>
        public static Dictionary<string, object> ReadRawObjectOrNull(string text)
            => ReadObjectOrNull(text, true);

        static Dictionary<string, object> ReadObjectOrNull(string text, bool raw)
        {
            if (string.IsNullOrWhiteSpace(text)) return null;
            try
            {
                var reader = new Reader(text, raw);
                var result = reader.ReadValue(0) as Dictionary<string, object>;
                return reader.AtEnd ? result : null;
            }
            catch (FormatException) { return null; }
        }

        /// <summary>Writes dictionaries and JSON literals produced by <see cref="ReadRawObjectOrNull"/>.</summary>
        public static string WriteRawObject(Dictionary<string, object> document)
        {
            var output = new StringBuilder();
            AppendObject(output, document, 0);
            return output.ToString();
        }

        static void AppendObject(StringBuilder output, Dictionary<string, object> document, int indent)
        {
            output.Append('{');
            bool first = true;
            foreach (var field in document)
            {
                if (!first) output.Append(',');
                first = false;
                output.Append('\n').Append(' ', indent + 4).Append('"');
                foreach (char c in field.Key)
                {
                    if (c == '"' || c == '\\') output.Append('\\').Append(c);
                    else if (c < ' ' || char.IsSurrogate(c))
                        output.Append("\\u").Append(((int)c).ToString("x4", CultureInfo.InvariantCulture));
                    else output.Append(c);
                }
                output.Append("\": ");
                if (field.Value is Dictionary<string, object> child) AppendObject(output, child, indent + 4);
                else output.Append((string)field.Value);
            }
            if (!first) output.Append('\n').Append(' ', indent);
            output.Append('}');
        }

        sealed class Reader
        {
            // Bound recursion for corrupt files while allowing nested future fields.
            const int MaxDepth = 64;
            static readonly Regex Number = new Regex(@"\G-?(0|[1-9][0-9]*)(\.[0-9]+)?([eE][+-]?[0-9]+)?", RegexOptions.CultureInvariant);
            readonly string m_Text;
            readonly bool m_Raw;
            int m_Index;

            public Reader(string text, bool raw) { m_Text = text; m_Raw = raw; }
            char Current => m_Index < m_Text.Length ? m_Text[m_Index] : '\0';
            public bool AtEnd { get { SkipWhitespace(); return m_Index == m_Text.Length; } }

            public object ReadValue(int depth)
            {
                if (depth > MaxDepth) throw new FormatException("JSON nesting too deep");
                SkipWhitespace();
                int start = m_Index;
                object value = ReadToken(depth);
                return m_Raw && !(value is Dictionary<string, object>)
                    ? m_Text.Substring(start, m_Index - start) : value;
            }

            object ReadToken(int depth)
            {
                switch (Current)
                {
                    case '{': return ReadObject(depth);
                    case '[': return ReadArray(depth);
                    case '"': return ReadString();
                    case 'n': ReadLiteral("null"); return null;
                    case 't': ReadLiteral("true"); return true;
                    case 'f': ReadLiteral("false"); return false;
                    default:
                        var token = Number.Match(m_Text, m_Index);
                        if (!token.Success) throw new FormatException("Invalid JSON value");
                        m_Index += token.Length;
                        // A syntactically valid number may be out of range for this runtime.
                        return double.TryParse(token.Value, NumberStyles.Float, CultureInfo.InvariantCulture, out double value)
                            ? value : double.NaN;
                }
            }

            Dictionary<string, object> ReadObject(int depth)
            {
                Require('{');
                var result = new Dictionary<string, object>(StringComparer.Ordinal);
                if (Take('}')) return result;
                do
                {
                    string key = ReadString();
                    Require(':');
                    result[key] = ReadValue(depth + 1);
                } while (Take(','));
                Require('}');
                return result;
            }

            List<object> ReadArray(int depth)
            {
                Require('[');
                var result = new List<object>();
                if (Take(']')) return result;
                do { result.Add(ReadValue(depth + 1)); } while (Take(','));
                Require(']');
                return result;
            }

            string ReadString()
            {
                Require('"');
                var value = new StringBuilder();
                while (m_Index < m_Text.Length)
                {
                    char c = m_Text[m_Index++];
                    if (c == '"') return value.ToString();
                    if (c < 0x20) throw new FormatException("Control character in JSON string");
                    value.Append(c == '\\' ? ReadEscape() : c);
                }
                throw new FormatException("Unterminated JSON string");
            }

            char ReadEscape()
            {
                switch (Current)
                {
                    case '"': m_Index++; return '"';
                    case '\\': m_Index++; return '\\';
                    case '/': m_Index++; return '/';
                    case 'b': m_Index++; return '\b';
                    case 'f': m_Index++; return '\f';
                    case 'n': m_Index++; return '\n';
                    case 'r': m_Index++; return '\r';
                    case 't': m_Index++; return '\t';
                    case 'u':
                        m_Index++;
                        if (m_Index + 4 > m_Text.Length ||
                            !ushort.TryParse(m_Text.Substring(m_Index, 4), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out ushort code))
                            throw new FormatException("Invalid JSON Unicode escape");
                        m_Index += 4;
                        return (char)code;
                    default: throw new FormatException("Invalid JSON escape");
                }
            }

            void ReadLiteral(string literal)
            {
                if (m_Text.Length - m_Index < literal.Length ||
                    string.CompareOrdinal(m_Text, m_Index, literal, 0, literal.Length) != 0)
                    throw new FormatException("Invalid JSON literal");
                m_Index += literal.Length;
            }

            bool Take(char c)
            {
                SkipWhitespace();
                if (Current != c) return false;
                m_Index++;
                return true;
            }

            void Require(char c)
            {
                if (!Take(c)) throw new FormatException("Missing JSON delimiter");
            }

            void SkipWhitespace()
            {
                while (Current == ' ' || Current == '\t' || Current == '\r' || Current == '\n') m_Index++;
            }
        }
    }
}
