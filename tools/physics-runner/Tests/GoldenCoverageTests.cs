using System;
using System.Globalization;
using System.IO;
using System.Linq;
using PhysicsRunner.Sim;
using Xunit;
using Xunit.Abstractions;

namespace PhysicsRunner.Tests
{
    public class GoldenCoverageTests
    {
        readonly ITestOutputHelper output;

        public GoldenCoverageTests(ITestOutputHelper output) => this.output = output;

        [Theory]
        [InlineData("brake_80_0_dry", 10)]
        [InlineData("launch_0_80_flat", 50)]
        public void GoldenTelemetry_OnlyAllowsPartialTrailingInterval(string id, int rowsPerSample)
        {
            string csv = Path.GetTempFileName();
            try
            {
                var scenario = Suites.Find(id);
                ScenarioRunner.Run(scenario, new RunOptions { CsvPath = csv });
                var trace = File.ReadAllLines(csv);
                var columns = trace[0].Split(',');
                var tail = trace[^1].Split(',');
                tail[Array.IndexOf(columns, "speed_kmh")] = "9999";
                int timeColumn = Array.IndexOf(columns, "t");
                int goldenSamples = File.ReadLines(Path.Combine(Golden.Dir, id + ".csv")).Count() - 1;

                foreach (int extraRows in new[] { 0, rowsPerSample - 1, rowsPerSample, 100 })
                {
                    var appended = Enumerable.Range(trace.Length, extraRows).Select(step =>
                    {
                        tail[timeColumn] = (step * scenario.dt).ToString("G6", CultureInfo.InvariantCulture);
                        return string.Join(",", tail);
                    });
                    File.WriteAllLines(csv, trace.Concat(appended));

                    var columnsCompared = Golden.Compare(id, csv, out var coverage);
                    output.WriteLine(coverage.ToString());
                    Assert.Equal(goldenSamples, coverage.ComparedSamples);
                    Assert.Equal(goldenSamples, coverage.GoldenSamples);
                    Assert.Equal(trace.Length - 1 + extraRows, coverage.TelemetryRows);
                    Assert.Equal(extraRows, coverage.SkippedTelemetryTail);
                    Assert.Equal(extraRows >= rowsPerSample, coverage.HasExtraSample);
                    Assert.NotEmpty(columnsCompared);
                    Assert.All(columnsCompared, column => Assert.Equal(extraRows < rowsPerSample, column.Passed));
                }
            }
            finally
            {
                File.Delete(csv);
            }
        }
    }
}
