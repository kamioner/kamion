using System;
using System.IO;
using System.Linq;
using PhysicsRunner.Sim;
using Xunit;

namespace PhysicsRunner.Tests
{
    public sealed class ScenarioIdentityTests : IDisposable
    {
        private readonly DirectoryInfo directory = Directory.CreateTempSubdirectory("physics-scenario-ids-");

        [Theory]
        [InlineData("""{"id":"probe"}""", """{"id":"probe"}""", "probe", "1.json' (id)", "2.json' (id)")]
        [InlineData("""{"id":"probe","variants":["solo","solo"]}""", null, "probe@solo", "1.json' (variants[0])", "1.json' (variants[1])")]
        [InlineData("""{"id":"probe","variants":["solo"]}""", """{"id":"probe@solo"}""", "probe@solo", "1.json' (variants[0])", "2.json' (id)")]
        [InlineData("""{"id":"probe"}""", """{"id":"PROBE"}""", "PROBE", "1.json' (id)", "2.json' (id)")]
        public void LoadAll_ReportsBothSourcesOfACollision(string first, string second, string id, string firstSource, string secondSource)
        {
            Write("1.json", Diagnostic(first));
            if (second != null) Write("2.json", Diagnostic(second));

            var error = Assert.Throws<FormatException>(() => Scenario.LoadAll(directory.FullName));
            Assert.Contains($"'{id}'", error.Message);
            Assert.Contains(firstSource, error.Message);
            Assert.Contains(secondSource, error.Message);
        }

        [Fact]
        public void LoadAll_PreservesDistinctIdsAndVariantOrder()
        {
            Write("1.json", """{"id":"probe","diagnosticOnly":true,"variants":["solo","empty"]}""");
            Write("2.json", """{"id":"other","diagnosticOnly":true}""");

            var scenarios = Scenario.LoadAll(directory.FullName);
            Assert.Equal(new[] { "probe@solo", "probe@empty", "other" }, scenarios.Select(scenario => scenario.id));
        }

        private static string Diagnostic(string json) => json.Insert(1, "\"diagnosticOnly\":true,");

        private void Write(string name, string json) => File.WriteAllText(Path.Combine(directory.FullName, name), json);

        public void Dispose() => directory.Delete(recursive: true);
    }
}
