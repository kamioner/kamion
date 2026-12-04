using System.Text;

namespace Game.UI.Navigation
{
    /// <summary>Street labels for the Inter atlas used by the maps and the cab navigator.</summary>
    public static class NavStreetName
    {
        public const string BaseGlyphs =
            " 0123456789,.:+-–/°%()ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyzĄĆĘŁŃÓŚŹŻąćęłńóśźż·";
        const string Fallback = "?";
        public const string ExtraGlyphs = "\"'üÜ„“”’‘…" + Fallback;
        public const string Glyphs = BaseGlyphs + ExtraGlyphs;

        public static string Prepare(string name)
        {
            // Both graph readers decode UTF-8. Normalize at the display boundary so graph names
            // and their indices retain the original spelling, including in older tile exports.
            string text = name.Normalize(NormalizationForm.FormC)
                .Replace("Aleja ", "al. ").Replace("Generała ", "gen. ").Replace("Rondo Pamięci ", "Rondo ");
            StringBuilder result = null;
            for (int i = 0; i < text.Length; i++)
            {
                char ch = text[i];
                if (Glyphs.IndexOf(ch) >= 0)
                {
                    result?.Append(ch);
                    continue;
                }

                result ??= new StringBuilder(text.Length).Append(text, 0, i);
                result.Append(char.IsWhiteSpace(ch) ? " " : Fallback);
                if (char.IsSurrogatePair(text, i)) i++;
            }
            return result?.ToString() ?? text;
        }
    }
}
