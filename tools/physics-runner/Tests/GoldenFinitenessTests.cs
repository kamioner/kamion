using System;
using System.Globalization;
using System.IO;
using System.Linq;
using PhysicsRunner.Sim;
using Xunit;

namespace PhysicsRunner.Tests
{
    public sealed class GoldenFinitenessTests : IDisposable
    {
        const string Scenario = "brake_80_0_dry";
        readonly string _root = Path.Combine(Path.GetTempPath(), "physics-golden-" + Guid.NewGuid());
        string Fresh => Path.Combine(_root, "fresh.csv");
        string GoldenDir => Path.Combine(_root, "golden");
        string Baseline => Path.Combine(GoldenDir, Scenario + ".csv");

        public GoldenFinitenessTests()
        {
            Directory.CreateDirectory(_root);
            File.WriteAllLines(Fresh, new[] { string.Join(",", Golden.Columns) }
                .Concat(Enumerable.Range(1, 30).Select(step => string.Join(",", Golden.Columns.Select(column =>
                    column == "t" ? (step / 100.0).ToString("G6", CultureInfo.InvariantCulture) : "1")))));
            Golden.Write(Scenario, Fresh, GoldenDir);
        }

        [Theory]
        [InlineData("NaN")]
        [InlineData("+Infinity")]
        [InlineData("-Infinity")]
        public void Compare_RejectsNonFiniteFreshTelemetry(string value)
        {
            SetCell(Fresh, 11, "speed_kmh", value);
            var error = Assert.Throws<InvalidDataException>(() => Golden.Compare(Scenario, Fresh, GoldenDir));
            AssertLocation(error, Fresh, 11, "speed_kmh", value);
        }

        [Theory]
        [InlineData("NaN")]
        [InlineData("+Infinity")]
        [InlineData("-Infinity")]
        public void Compare_RejectsNonFiniteBaseline(string value)
        {
            SetCell(Baseline, 2, "speed_kmh", value);
            var error = Assert.Throws<InvalidDataException>(() => Golden.Compare(Scenario, Fresh, GoldenDir));
            AssertLocation(error, Baseline, 2, "speed_kmh", value);
        }

        [Theory]
        [InlineData("NaN", 11)]
        [InlineData("+Infinity", 11)]
        [InlineData("-Infinity", 11)]
        [InlineData("NaN", 12)]
        public void Write_RejectsNonFiniteTelemetryAndPreservesBaseline(string value, int line)
        {
            var before = File.ReadAllBytes(Baseline);
            SetCell(Fresh, line, "speed_kmh", value);
            var error = Assert.Throws<InvalidDataException>(() => Golden.Write(Scenario, Fresh, GoldenDir));
            AssertLocation(error, Fresh, line, "speed_kmh", value);
            Assert.Equal(before, File.ReadAllBytes(Baseline));
        }

        [Fact]
        public void Compare_RejectsNonFiniteTimeInUnsampledRow()
        {
            SetCell(Fresh, 12, "t", "NaN");
            var error = Assert.Throws<InvalidDataException>(() => Golden.Compare(Scenario, Fresh, GoldenDir));
            AssertLocation(error, Fresh, 12, "t", "NaN");
        }

        [Fact]
        public void Compare_RejectsNonFiniteBaselineBeyondComparedRows()
        {
            File.WriteAllLines(Fresh, File.ReadAllLines(Fresh).Take(21).ToArray());
            SetCell(Baseline, 4, "speed_kmh", "1e999");
            var error = Assert.Throws<InvalidDataException>(() => Golden.Compare(Scenario, Fresh, GoldenDir));
            AssertLocation(error, Baseline, 4, "speed_kmh", "1e999");
        }

        [Fact]
        public void WriteAndCompare_AcceptFiniteTelemetry()
        {
            var results = Golden.Compare(Scenario, Fresh, GoldenDir);
            Assert.Equal(Golden.Columns.Length - 1, results.Count);
            Assert.All(results, result => Assert.True(result.Passed, result.ToString()));
        }

        static void SetCell(string path, int line, string column, string value)
        {
            var lines = File.ReadAllLines(path);
            var fields = lines[line - 1].Split(',');
            fields[Array.IndexOf(lines[0].Split(','), column)] = value;
            lines[line - 1] = string.Join(",", fields);
            File.WriteAllLines(path, lines);
        }

        static void AssertLocation(InvalidDataException error, string path, int line, string column, string value)
        {
            Assert.Contains(path, error.Message);
            Assert.Contains($"line {line},", error.Message);
            Assert.Contains($"column '{column}'", error.Message);
            Assert.Contains($"'{value}'", error.Message);
        }

        public void Dispose() => Directory.Delete(_root, recursive: true);
    }
}
