using System;
using System.IO;
using System.Linq;
using System.Text;
using Game.UI.Navigation;
using Xunit;
using Xunit.Abstractions;

namespace NavRunner.Tests;

public sealed class NavStreetNameTests
{
    readonly ITestOutputHelper m_Output;

    public NavStreetNameTests(ITestOutputHelper output) => m_Output = output;

    [Theory]
    [InlineData("Aleja Łąkowa – Żółć", "al. Łąkowa – Żółć")]
    [InlineData("Generała George'a Smitha Pattona", "gen. George'a Smitha Pattona")]
    [InlineData("Rondo „Łąka” i O’Neill…", "Rondo „Łąka” i O’Neill…")]
    [InlineData("Kapitana Kazimierza Kamieńskiego \"Huzar\"", "Kapitana Kazimierza Kamieńskiego \"Huzar\"")]
    [InlineData("Rondo kapitana Kazimierza Wünschego", "Rondo kapitana Kazimierza Wünschego")]
    [InlineData("Rondo Pamięci Łąka\u00A0☃🚚", "Rondo Łąka ??")]
    [InlineData("", "")]
    public void PreparesNfcAndNfdNames(string source, string expected)
    {
        Assert.Equal(expected, NavStreetName.Prepare(source.Normalize(NormalizationForm.FormC)));
        Assert.Equal(expected, NavStreetName.Prepare(source.Normalize(NormalizationForm.FormD)));
        Assert.All(expected, ch => Assert.Contains(ch, NavStreetName.Glyphs));
    }

    [Theory]
    [InlineData("KNAV", false)]
    [InlineData("KRTG", true)]
    public void CurrentExportsKeepEveryCharacterAfterAbbreviation(string magic, bool route)
    {
        var root = new DirectoryInfo(AppContext.BaseDirectory);
        while (root != null && !Directory.Exists(Path.Combine(root.FullName, "game", "Assets")))
            root = root.Parent;
        Assert.NotNull(root);
        var files = Directory.GetFiles(Path.Combine(root.FullName,
                "game", "Assets", "_Project", "UI", "Resources", "CabDisplay", "Nav"), "*.bytes")
            .Where(path => path.EndsWith("_route.bytes", StringComparison.Ordinal) == route)
            .OrderBy(path => path, StringComparer.Ordinal).ToArray();
        Assert.NotEmpty(files);

        var names = files.SelectMany(path => ReadNames(path, magic)).Distinct(StringComparer.Ordinal)
            .Where(name => name.Length > 0).OrderBy(name => name, StringComparer.Ordinal).ToArray();
        Assert.NotEmpty(names);
        var missingBefore = names.SelectMany(name => name).Distinct()
            .Where(ch => !NavStreetName.BaseGlyphs.Contains(ch)).OrderBy(ch => ch);
        m_Output.WriteLine($"{magic}: {files.Length} files, {names.Length} names, " +
            $"{names.Count(name => !name.IsNormalized())} require NFC.");
        foreach (char ch in missingBefore)
            m_Output.WriteLine($"U+{(int)ch:X4} {ch}: {string.Join(" | ", names.Where(name => name.Contains(ch)))}");

        Assert.All(names, name =>
        {
            string expected = name.Normalize(NormalizationForm.FormC)
                .Replace("Aleja ", "al. ").Replace("Generała ", "gen. ").Replace("Rondo Pamięci ", "Rondo ");
            Assert.Equal(expected, NavStreetName.Prepare(name));
            Assert.All(expected, ch => Assert.Contains(ch, NavStreetName.Glyphs));
        });
    }

    static string[] ReadNames(string path, string magic)
    {
        using var reader = new BinaryReader(File.OpenRead(path), new UTF8Encoding(false, true));
        Assert.Equal(magic, Encoding.ASCII.GetString(reader.ReadBytes(4)));
        ushort version = reader.ReadUInt16();
        Assert.InRange(version, 1, magic == "KNAV" ? 2 : 3);
        if (magic == "KNAV") reader.BaseStream.Position += 4 * sizeof(float);
        var names = new string[reader.ReadUInt16()];
        for (int i = 0; i < names.Length; i++)
        {
            int length = reader.ReadUInt16();
            var bytes = reader.ReadBytes(length);
            Assert.Equal(length, bytes.Length);
            names[i] = new UTF8Encoding(false, true).GetString(bytes);
        }
        return names;
    }
}
