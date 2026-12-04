using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using PhysicsRunner.Sim;
using Xunit;

namespace PhysicsRunner.Tests
{
    public sealed class GoldenSchemaTests : IDisposable
    {
        private const string Id = "brake_80_0_dry";
        private readonly DirectoryInfo directory = Directory.CreateTempSubdirectory("physics-golden-schema-");
        private string FreshPath => Path.Combine(directory.FullName, "fresh.csv");
        private string GoldenPath => Path.Combine(directory.FullName, Id + ".csv");

        [Theory]
        [InlineData(true, "a_lat", false)]
        [InlineData(false, "a_lat", false)]
        [InlineData(true, "t", false)]
        [InlineData(false, "t", false)]
        [InlineData(true, "a_lat", true)]
        [InlineData(false, "a_lat", true)]
        public void Compare_RejectsInvalidHeader(bool fresh, string column, bool duplicate)
        {
            WriteTrace(GoldenPath, Golden.Columns, 1);
            WriteTrace(FreshPath, Golden.Columns, 10);
            string path = fresh ? FreshPath : GoldenPath;
            WriteTrace(path, WithInvalidHeader(column, duplicate), fresh ? 10 : 1);

            var error = Assert.Throws<InvalidDataException>(() => Golden.Compare(Id, FreshPath, directory.FullName));
            Assert.Contains(path, error.Message);
            Assert.Contains(duplicate ? "duplicate header" : "missing required columns", error.Message);
            Assert.Contains(column, error.Message);
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void Write_RejectsInvalidHeaderAndPreservesExistingGolden(bool duplicate)
        {
            WriteTrace(GoldenPath, Golden.Columns, 2);
            var previous = File.ReadAllBytes(GoldenPath);
            WriteTrace(FreshPath, WithInvalidHeader("a_lat", duplicate), 10);

            var error = Assert.Throws<InvalidDataException>(() => Golden.Write(Id, FreshPath, directory.FullName));
            Assert.Contains(FreshPath, error.Message);
            Assert.Contains("a_lat", error.Message);
            Assert.Equal(previous, File.ReadAllBytes(GoldenPath));
        }

        [Fact]
        public void CompleteTrace_RoundTripsWithReorderedColumnsAndExtraTelemetry()
        {
            WriteTrace(FreshPath, Enumerable.Reverse(Golden.Columns).Append("extra"), 10);

            Golden.Write(Id, FreshPath, directory.FullName);
            Assert.Equal(string.Join(",", Golden.Columns), File.ReadLines(GoldenPath).First());
            Assert.Equal(string.Join(",", Golden.Columns.Select(column => ValueFor(column, 0.1))), File.ReadLines(GoldenPath).Skip(1).Single());
            var results = Golden.Compare(Id, FreshPath, directory.FullName);
            Assert.Equal(17, results.Count);
            Assert.All(results, result => Assert.True(result.Passed, result.ToString()));
        }

        private static string[] WithInvalidHeader(string column, bool duplicate) =>
            duplicate ? Golden.Columns.Append(column).ToArray() : Golden.Columns.Where(name => name != column).ToArray();

        private static string ValueFor(string column, double time) => column switch
        {
            "t" => time.ToString("G6", CultureInfo.InvariantCulture),
            "a_lat" => "0",
            _ => (Array.IndexOf(Golden.Columns, column) + 2).ToString(CultureInfo.InvariantCulture),
        };

        private void WriteTrace(string path, IEnumerable<string> columns, int samples)
        {
            string[] header = columns.ToArray();
            double rate = path == FreshPath ? 100.0 : 10.0;
            var rows = Enumerable.Range(1, samples)
                .Select(step => string.Join(",", header.Select(column => ValueFor(column, step / rate))));
            File.WriteAllLines(path, new[] { string.Join(",", header) }.Concat(rows));
        }

        public void Dispose() => directory.Delete(recursive: true);
    }
}
