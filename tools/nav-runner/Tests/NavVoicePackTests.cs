using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text.Json;
using Game.Core.Navigation;
using Xunit;
using Xunit.Abstractions;

namespace NavRunner.Tests
{
    public sealed class NavVoicePackTests
    {
        static readonly string[] Streets =
        {
            "Generała Władysława Andersa", "Generała Stanisława Maczka", "Aleja Tysiąclecia Państwa Polskiego",
            "Bitwy Białostockiej", "Białostoczek", "Kombatantów", "Michała Motoszko", "Stefana Batorego",
            "Władysława Bełzy", "Wileńska", "Sokólska", "Grodzieńska", "Brzeska", "Buska", "Kowieńska",
            "Lidzka", "Olsztyńska", "Racławicka", "Sitarska", "Skidelska", "Wołkowyska", "Łańcucka", "Świsłocka",
        };
        static readonly string[] Rings =
        {
            "Rondo Krzysztofa Jakuba Putry", "Rondo Pamięci Bieżeństwa",
            "Rondo Jana Nowaka-Jeziorańskiego", "Rondo Pamięci Męczeństwa Kresowian",
        };

        readonly ITestOutputHelper output;

        public NavVoicePackTests(ITestOutputHelper output) => this.output = output;

        [Fact]
        public void RuntimeKeysMatchManifestAndWavSignatures()
        {
            var required = RuntimeKeys(output);
            var (folder, manifest) = ReadManifest();
            Assert.Empty(KeyErrors(manifest, required));
            foreach (var clip in manifest.clips)
            {
                string path = Path.Combine(folder, clip.file);
                Assert.True(File.Exists(path), $"Missing WAV for {clip.key}: {path}");
                byte[] bytes = File.ReadAllBytes(path);
                Assert.True(bytes.Length > 12 && bytes.AsSpan(0, 4).SequenceEqual("RIFF"u8)
                    && bytes.AsSpan(8, 4).SequenceEqual("WAVE"u8), $"Invalid RIFF/WAVE for {clip.key}: {path}");
                Assert.True(string.Equals(clip.sha256, Convert.ToHexString(SHA256.HashData(bytes)),
                    StringComparison.OrdinalIgnoreCase), $"SHA-256 mismatch for {clip.key}: {path}");
            }
            output.WriteLine($"Runtime keys: {required.Count}; manifest entries: {manifest.clips.Length}; RIFF/WAVE and SHA-256 matches: {manifest.clips.Length}");
            var manifestOnly = manifest.clips.Select(c => c.key).Except(required).OrderBy(k => k, StringComparer.Ordinal).ToArray();
            output.WriteLine("Manifest only: " + string.Join(", ", manifestOnly));
            Assert.Equal(new[] { "GPS_B14_01", "GPS_B14_02" }, manifestOnly);
        }

        [Theory]
        [InlineData(false, "Missing key GPS_B02_01")]
        [InlineData(true, "Duplicate key GPS_B02_01")]
        public void DetectsMissingOrDuplicateKeyInManifestCopy(bool duplicate, string expected)
        {
            var (_, manifest) = ReadManifest();
            const string key = "GPS_B02_01";
            var clips = duplicate
                ? manifest.clips.Append(manifest.clips.Single(c => c.key == key)).ToArray()
                : manifest.clips.Where(c => c.key != key).ToArray();
            // Update the declared count so the test must detect the key error itself.
            var copy = new Manifest(clips.Length, clips);
            string error = Assert.Single(KeyErrors(copy, RuntimeKeys()));
            output.WriteLine($"Manifest copy: {copy.clip_count} entries; {error}");
            Assert.Equal(expected, error);
        }

        static HashSet<string> RuntimeKeys(ITestOutputHelper details = null)
        {
            var required = new HashSet<string>(StringComparer.Ordinal);
            var maneuvers = Enum.GetValues<Maneuver>();
            foreach (var maneuver in maneuvers)
            {
                var byBand = new List<string>();
                for (int band = 0; band <= NavVoice.NowBand; band++)
                    byBand.Add(string.Join("+", Add(maneuver, band)));
                details?.WriteLine($"{maneuver}: {string.Join(" | ", byBand.Select(s => s.Length == 0 ? "-" : s))}");
            }

            var exits = new SortedSet<string>(StringComparer.Ordinal);
            foreach (float angle in new[] { -151f, -150f, 150f, 151f })
                for (byte exit = 0; exit <= 6; exit++)
                    exits.UnionWith(Add(Maneuver.Roundabout, NavVoice.NowBand, angle: angle, exit: exit).Skip(1));
            details?.WriteLine("Roundabout exits: " + string.Join(", ", exits));

            foreach (string ring in Rings)
            {
                var keys = Add(Maneuver.Roundabout, NavVoice.NowBand, exit: 2, ring: ring);
                details?.WriteLine($"{ring}: {string.Join("+", keys)}");
            }
            foreach (string street in Streets)
                Add(Maneuver.Right, NavVoice.NowBand, street: street);
            foreach (var then in maneuvers)
                Add(Maneuver.Right, NavVoice.NowBand, then: then);
            foreach (uint mask in new uint[] { 0, 4, 1, 2, 6, 3 })
                Add(Maneuver.Right, NavVoice.NowBand, lanes: mask);
            return required;

            string[] Add(Maneuver maneuver, int band, float angle = 0, byte exit = 0, string ring = "",
                string street = "", Maneuver? then = null, uint lanes = 0)
            {
                var graph = new RouteGraph { Names = new[] { "", ring, street } };
                var path = new RoutePath(1, 0) { Count = 1 };
                path.Name[0] = 1;
                path.AddManeuver(0, maneuver, angle, exit, 2);
                if (then.HasValue) path.AddManeuver(0, then.Value, 0, 0, 0);
                var guidance = new NavGuidance
                {
                    Next = 0,
                    NextExit = exit,
                    Then = then.HasValue ? 1 : -1,
                    NextLaneCount = 3,
                    NextLanesRec = lanes,
                };
                var buffer = new VoiceClip[6];
                int count = NavVoice.PlanBand(graph, path, ref guidance, band, buffer);
                var keys = buffer.Take(count).Select(c => Key(c.Block, c.Index)).ToArray();
                required.UnionWith(keys);
                return keys;
            }
        }

        static IEnumerable<string> KeyErrors(Manifest manifest, HashSet<string> required)
        {
            if (manifest.clip_count != manifest.clips.Length)
                yield return "Manifest clip_count differs from the number of entries";
            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (var clip in manifest.clips)
            {
                // The importer indexes the bank by block/index.
                string canonical = Key(clip.block, clip.index);
                if (clip.key != canonical) yield return $"Key {clip.key} differs from block/index {canonical}";
                if (!seen.Add(canonical)) yield return $"Duplicate key {canonical}";
            }
            foreach (string missing in required.Except(seen).OrderBy(k => k, StringComparer.Ordinal))
                yield return $"Missing key {missing}";
        }

        static string Key(int block, int index) => FormattableString.Invariant($"GPS_B{block:00}_{index:00}");

        static (string folder, Manifest manifest) ReadManifest()
        {
            const string relativePath = "game/Assets/_Project/Audio/Voice/gps_manifest.json";
            for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir != null; dir = dir.Parent)
            {
                string path = Path.Combine(dir.FullName, relativePath);
                if (File.Exists(path))
                    return (Path.GetDirectoryName(path), JsonSerializer.Deserialize<Manifest>(File.ReadAllText(path)));
            }
            throw new FileNotFoundException(relativePath);
        }

        sealed record Manifest(int clip_count, Clip[] clips);
        sealed record Clip(string key, int block, int index, string file, string sha256);
    }
}
