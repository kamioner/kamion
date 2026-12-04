using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text.Json.Nodes;
using Game.Core.Navigation;
using UnityEngine;
using Xunit;

namespace NavRunner.Tests
{
    public sealed class RunnerReportTests : IDisposable
    {
        const string Region = "bialystok-industrial-c";
        readonly string directory = Directory.CreateTempSubdirectory("nav-runner-").FullName;
        readonly string golden = Path.Combine(AppContext.BaseDirectory, "golden_routes.json");

        [Fact]
        public void DefaultAndExplicitSnapshotAgreeOnGraphAndRoutes()
        {
            var bytes = DefaultGraphBytes();
            string frozenGraph = Path.Combine(directory, "frozen.bytes");
            File.WriteAllBytes(frozenGraph, bytes);
            string first = Path.Combine(directory, "first.json");
            string second = Path.Combine(directory, "second.json");
            Assert.Equal(0, Program.Main(new[] { golden, "--report", first }));
            Assert.Equal(0, Program.Main(new[] { "--krtg", frozenGraph, "--krtg-region", Region, "--report", second, golden }));

            var a = Read(first);
            var b = Read(second);
            Assert.Equal(1, (int)a["schemaVersion"]);
            Assert.Equal(Region, (string)a["graph"]["region"]);
            Assert.Equal(Region, (string)a["golden"]["region"]);
            Assert.Equal("resource", (string)a["graph"]["regionSource"]);
            Assert.Equal(RouteGraph.ResourceFolder + Region + RouteGraph.ResourceSuffix, (string)a["graph"]["input"]);
            Assert.Equal("argument", (string)b["graph"]["regionSource"]);
            Assert.Equal(frozenGraph, (string)b["graph"]["input"]);
            Assert.Equal(RouteGraph.Parse(bytes).Version, (int)a["graph"]["version"]);
            Assert.Equal(Hash(bytes), (string)a["graph"]["sha256"]);
            Assert.Equal(Hash(File.ReadAllBytes(golden)), (string)a["golden"]["sha256"]);
            var expectedIds = Read(golden)["routes"].AsArray().Select(route => (string)route["id"]).ToArray();
            var reportedIds = a["golden"]["routes"].AsArray().Select(route => (string)route["id"]).ToArray();
            Assert.Equal(expectedIds.Length, (int)a["golden"]["planned"]);
            Assert.Equal(expectedIds, reportedIds);
            Assert.Equal(reportedIds.Length, reportedIds.Distinct(StringComparer.Ordinal).Count());
            Assert.Equal(0, (int)a["golden"]["mismatches"]);
            Assert.Equal(0L, (long)a["timing"]["allocatedBytes"]);
            Assert.True((bool)a["passed"]);
            foreach (var report in new[] { a, b })
            {
                var timing = report["timing"].AsObject();
                Assert.True((double)timing["msPerPlan"] >= 0);
                timing.Remove("msPerPlan");
                report["graph"].AsObject().Remove("regionSource");
                report["graph"].AsObject().Remove("input");
            }
            Assert.True(JsonNode.DeepEquals(a, b));
        }

        [Theory]
        [InlineData(false, "\"synthetic-other-region\"", "does not match")]
        [InlineData(true, "\"synthetic-other-region\"", "does not match")]
        [InlineData(false, null, "non-empty string 'region'")]
        [InlineData(false, "null", "non-empty string 'region'")]
        [InlineData(false, "123", "non-empty string 'region'")]
        [InlineData(false, "\" \"", "non-empty string 'region'")]
        public void InvalidGoldenRegionFailsBeforePlanning(bool useKrtg, string regionJson, string expectedError)
        {
            var doc = Read(golden);
            if (regionJson == null)
                doc.AsObject().Remove("region");
            else
                doc["region"] = JsonNode.Parse(regionJson);
            string input = Path.Combine(directory, "invalid-region.json");
            File.WriteAllText(input, doc.ToJsonString());
            string output = Path.Combine(directory, "report.json");
            var args = new List<string> { input, "--report", output };
            byte[] graph = DefaultGraphBytes();
            if (useKrtg)
            {
                string path = Path.Combine(directory, Region + "_route.bytes");
                File.WriteAllBytes(path, graph);
                args.AddRange(new[] { "--krtg", path });
            }

            Assert.Equal(2, Program.Main(args.ToArray()));

            var report = Read(output);
            Assert.False((bool)report["passed"]);
            Assert.Equal(Region, (string)report["graph"]["region"]);
            Assert.Equal(useKrtg ? "filename" : "resource", (string)report["graph"]["regionSource"]);
            Assert.Equal(Hash(graph), (string)report["graph"]["sha256"]);
            Assert.Contains(expectedError, (string)report["golden"]["error"]);
            Assert.Equal(0, (int)report["golden"]["planned"]);
            Assert.Empty(report["golden"]["routes"].AsArray());
            Assert.Null(report["timing"]);
        }

        [Fact]
        public void CanonicalKrtgFilenameSuppliesTheRegion()
        {
            const string region = "synthetic-other-region";
            string path = Path.Combine(directory, region + "_route.bytes");
            byte[] graph = DefaultGraphBytes();
            File.WriteAllBytes(path, graph);
            var doc = Read(golden);
            doc["region"] = region;
            string input = Path.Combine(directory, "matching-region.json");
            File.WriteAllText(input, doc.ToJsonString());
            string output = Path.Combine(directory, "report.json");

            Assert.Equal(0, Program.Main(new[] { input, "--krtg", path, "--report", output }));

            var report = Read(output);
            Assert.Equal(region, (string)report["graph"]["region"]);
            Assert.Equal("filename", (string)report["graph"]["regionSource"]);
            Assert.Equal(path, (string)report["graph"]["input"]);
            Assert.Equal(Hash(graph), (string)report["graph"]["sha256"]);
            Assert.Equal(region, (string)report["golden"]["region"]);
            Assert.Equal(doc["routes"].AsArray().Count, (int)report["golden"]["planned"]);
            Assert.True((bool)report["passed"]);
        }

        [Theory]
        [InlineData("frozen.bytes", null)]
        [InlineData("bialystok-industrial-c_route.bytes", "synthetic-other-region")]
        [InlineData(null, "bialystok-industrial-c")]
        public void MissingOrConflictingGraphIdentityIsAUsageError(string filename, string region)
        {
            var args = new List<string> { golden };
            if (filename != null)
            {
                string path = Path.Combine(directory, filename);
                File.WriteAllBytes(path, DefaultGraphBytes());
                args.AddRange(new[] { "--krtg", path });
            }
            if (region != null)
                args.AddRange(new[] { "--krtg-region", region });
            string output = Path.Combine(directory, "report.json");
            args.AddRange(new[] { "--report", output });

            Assert.Equal(1, Program.Main(args.ToArray()));
            Assert.False(File.Exists(output));
        }

        [Fact]
        public void ChangedExpectationsAreRecordedAndFailTheRun()
        {
            var doc = Read(golden);
            var expected = doc["routes"][0];
            string id = (string)expected["id"];
            double changedLength = (double)expected["lengthM"] + (double)doc["lengthTolM"] + 100;
            expected["lengthM"] = changedLength;
            expected["maneuvers"][0]["type"] = "ChangedExpectation";
            string changed = Path.Combine(directory, "changed.json");
            string output = Path.Combine(directory, "report.json");
            File.WriteAllText(changed, doc.ToJsonString());

            Assert.Equal(2, Program.Main(new[] { changed, "--report", output }));

            var report = Read(output);
            Assert.False((bool)report["passed"]);
            Assert.Equal(1, (int)report["golden"]["mismatches"]);
            Assert.Equal(Hash(File.ReadAllBytes(changed)), (string)report["golden"]["sha256"]);
            var actual = report["golden"]["routes"][0];
            Assert.Equal(id, (string)actual["id"]);
            Assert.Equal("Ok", (string)actual["planStatus"]);
            Assert.False((bool)actual["lengthMatches"]);
            Assert.False((bool)actual["maneuversMatch"]);
            Assert.Equal(changedLength, (double)actual["expectedLengthM"]);
            Assert.Equal("ChangedExpectation", (string)actual["expectedManeuvers"][0]["type"]);
            Assert.NotEqual("ChangedExpectation", (string)actual["maneuvers"][0]["type"]);
        }

        [Theory]
        [InlineData(true, 0)]
        [InlineData(false, 2)]
        public void PlannerCostAloneCanFailTheRun(bool useRecordedCost, int exitCode)
        {
            var doc = Read(golden);
            var expected = doc["routes"][0];
            if (!useRecordedCost)
                expected["costS"] = 9999d;
            string input = Path.Combine(directory, "cost.json");
            string output = Path.Combine(directory, "report.json");
            File.WriteAllText(input, doc.ToJsonString());

            Assert.Equal(exitCode, Program.Main(new[] { input, "--report", output }));

            var report = Read(output);
            var goldenResult = report["golden"];
            Assert.Equal(doc["routes"].AsArray().Count, (int)goldenResult["planned"]);
            Assert.Equal(useRecordedCost ? 0 : 1, (int)goldenResult["mismatches"]);
            Assert.Null(goldenResult["error"]);
            Assert.Equal(useRecordedCost, (bool)report["passed"]);
            var route = goldenResult["routes"][0];
            Assert.Equal((string)expected["id"], (string)route["id"]);
            Assert.Equal("Ok", (string)route["planStatus"]);
            Assert.Equal(useRecordedCost, (bool)route["matches"]);
            Assert.True((bool)route["lengthMatches"]);
            Assert.True((bool)route["maneuversMatch"]);
            Assert.Equal(useRecordedCost, (bool)route["costMatches"]);
            Assert.Equal((double)expected["costS"], (double)route["expectedCostSeconds"]);
            Assert.Equal(1.1, (double)route["costToleranceSeconds"]);
        }

        [Fact]
        public void PlannerCostToleranceIncludesTheBoundary()
        {
            Assert.True(GoldenCost.Matches(0, 1.1));
            Assert.True(GoldenCost.Matches(1.1, 0));
            Assert.False(GoldenCost.Matches(0, Math.BitIncrement(1.1)));
            Assert.False(GoldenCost.Matches(Math.BitIncrement(1.1), 0));
        }

        [Theory]
        [InlineData(null)]
        [InlineData("null")]
        [InlineData("\"156.6\"")]
        [InlineData("-1")]
        [InlineData("1e999")]
        public void InvalidPlannerCostIsReportedAsGoldenError(string json)
        {
            var doc = Read(golden);
            var firstRoute = doc["routes"][0].AsObject();
            if (json == null)
                firstRoute.Remove("costS");
            else
                firstRoute["costS"] = JsonNode.Parse(json);
            string input = Path.Combine(directory, "invalid-cost.json");
            string output = Path.Combine(directory, "report.json");
            File.WriteAllText(input, doc.ToJsonString());

            Assert.Equal(2, Program.Main(new[] { input, "--report", output }));

            var report = Read(output);
            Assert.False((bool)report["passed"]);
            string error = (string)report["golden"]["error"];
            Assert.Contains((string)firstRoute["id"], error);
            Assert.Contains("costS", error);
        }

        [Theory]
        [InlineData(1, 0)]
        [InlineData(90, 2)]
        public void AngleOnlyMutationIsChecked(double offsetDeg, int expectedExitCode)
        {
            var doc = Read(golden);
            var expectedRoute = doc["routes"][0];
            var expectedManeuver = expectedRoute["maneuvers"][0];
            double changedTurn = (double)expectedManeuver["turnDeg"] + offsetDeg;
            expectedManeuver["turnDeg"] = changedTurn;
            string changed = Path.Combine(directory, "angle.json");
            string output = Path.Combine(directory, "report.json");
            File.WriteAllText(changed, doc.ToJsonString());

            Assert.Equal(expectedExitCode, Program.Main(new[] { changed, "--report", output }));

            bool matches = expectedExitCode == 0;
            var report = Read(output);
            var reportGolden = report["golden"];
            Assert.Null(reportGolden["error"]);
            Assert.Equal(matches ? 0 : 1, (int)reportGolden["mismatches"]);
            Assert.Equal(matches, (bool)report["passed"]);
            var route = reportGolden["routes"][0];
            Assert.Equal((string)expectedRoute["id"], (string)route["id"]);
            Assert.True((bool)route["lengthMatches"]);
            Assert.Equal(matches, (bool)route["maneuversMatch"]);
            Assert.Equal(changedTurn, (double)route["expectedManeuvers"][0]["turnDeg"]);
            Assert.Equal((double)doc["turnTolDeg"], (double)route["turnToleranceDeg"]);
            var indices = route["turnMismatchIndices"].AsArray();
            if (matches)
                Assert.Empty(indices);
            else
                Assert.Equal(0, (int)Assert.Single(indices));
        }

        [Theory]
        [InlineData(1, 0)]
        [InlineData(100, 2)]
        public void PositionOnlyMutationIsChecked(double offsetM, int expectedExitCode)
        {
            var doc = Read(golden);
            var expectedRoute = doc["routes"][0];
            var expectedManeuver = expectedRoute["maneuvers"][0];
            double changedStation = (double)expectedManeuver["atM"] + offsetM;
            expectedManeuver["atM"] = changedStation;
            string input = Path.Combine(directory, "position.json");
            string output = Path.Combine(directory, "report.json");
            File.WriteAllText(input, doc.ToJsonString());

            Assert.Equal(expectedExitCode, Program.Main(new[] { input, "--report", output }));

            bool matches = expectedExitCode == 0;
            var result = Read(output)["golden"];
            Assert.Null(result["error"]);
            Assert.Equal(matches ? 0 : 1, (int)result["mismatches"]);
            var route = result["routes"][0];
            Assert.Equal((string)expectedRoute["id"], (string)route["id"]);
            Assert.True((bool)route["lengthMatches"]);
            Assert.Equal(matches, (bool)route["maneuversMatch"]);
            Assert.Equal(changedStation, (double)route["expectedManeuvers"][0]["atM"]);
            Assert.Equal((double)doc["maneuverPositionTolM"], (double)route["maneuverPositionToleranceM"]);
            Assert.Empty(route["turnMismatchIndices"].AsArray());
            var indices = route["positionMismatchIndices"].AsArray();
            if (matches)
                Assert.Empty(indices);
            else
                Assert.Equal(0, (int)Assert.Single(indices));
        }

        [Fact]
        public void LegacyGoldenRunsAndWriterAddsPositionCoverage()
        {
            var doc = Read(golden);
            doc.AsObject().Remove("maneuverPositionTolM");
            foreach (var route in doc["routes"].AsArray())
                foreach (var maneuver in route["maneuvers"].AsArray())
                    maneuver.AsObject().Remove("atM");

            string input = Path.Combine(directory, "legacy.json");
            string output = Path.Combine(directory, "report.json");
            File.WriteAllText(input, doc.ToJsonString());
            Assert.Equal(0, Program.Main(new[] { input, "--report", output }));
            foreach (var route in Read(output)["golden"]["routes"].AsArray())
            {
                Assert.True(route.AsObject().ContainsKey("maneuverPositionToleranceM"));
                Assert.Null(route["maneuverPositionToleranceM"]);
            }

            Assert.Equal(0, Program.Main(new[] { "--write-golden", input }));
            var upgraded = Read(input);
            Assert.Equal(2.0, (double)upgraded["maneuverPositionTolM"]);
            foreach (var route in upgraded["routes"].AsArray())
                foreach (var maneuver in route["maneuvers"].AsArray())
                    Assert.True((double)maneuver["atM"] >= 0);
            Assert.Equal(0, Program.Main(new[] { input }));
        }

        [Theory]
        [InlineData(false, "G01 man[0]: missing atM")]
        [InlineData(true, "G01 man[0]: atM requires maneuverPositionTolM")]
        public void PartialPositionContractFails(bool removeTolerance, string expectedError)
        {
            var doc = Read(golden);
            if (removeTolerance)
                doc.AsObject().Remove("maneuverPositionTolM");
            else
                doc["routes"][0]["maneuvers"][0].AsObject().Remove("atM");
            string input = Path.Combine(directory, "partial-position.json");
            string output = Path.Combine(directory, "report.json");
            File.WriteAllText(input, doc.ToJsonString());

            Assert.Equal(2, Program.Main(new[] { input, "--report", output }));
            Assert.Contains(expectedError, (string)Read(output)["golden"]["error"]);
        }

        [Theory]
        [InlineData("", null)]
        [InlineData("{\"lengthTolM\":2}", "'routes' array")]
        [InlineData("{\"lengthTolM\":2,\"routes\":null}", "'routes' array")]
        [InlineData("{\"lengthTolM\":2,\"routes\":[]}", "at least one route")]
        public void InvalidRouteListIsReportedAsGoldenError(string json, string expectedError)
        {
            string input = Path.Combine(directory, "invalid.json");
            string output = Path.Combine(directory, "report.json");
            File.WriteAllText(input, json);

            Assert.Equal(2, Program.Main(new[] { input, "--report", output }));

            var report = Read(output);
            Assert.False((bool)report["passed"]);
            var goldenResult = report["golden"];
            string error = (string)goldenResult["error"];
            Assert.False(string.IsNullOrWhiteSpace(error));
            if (expectedError != null)
                Assert.Contains(expectedError, error);
            Assert.Equal(0, (int)goldenResult["planned"]);
            Assert.Equal(0, (int)goldenResult["mismatches"]);
            Assert.Empty(goldenResult["routes"].AsArray());
            Assert.Equal(Hash(File.ReadAllBytes(input)), (string)goldenResult["sha256"]);
        }

        [Fact]
        public void DuplicateIdIsRejectedBeforePlanningAnyRoute()
        {
            var doc = Read(golden);
            var routes = doc["routes"].AsArray();
            string duplicate = (string)routes[0]["id"];
            routes[^1]["id"] = duplicate;

            AssertRejectedIds(doc, routes.Count, $"duplicate 'id' \"{duplicate}\"");
        }

        [Theory]
        [InlineData("\"\"")]
        [InlineData("\"   \"")]
        [InlineData("null")]
        [InlineData("123")]
        [InlineData(null)]
        public void InvalidIdIsRejectedBeforePlanningAnyRoute(string idJson)
        {
            var doc = Read(golden);
            var routes = doc["routes"].AsArray();
            var last = routes[^1].AsObject();
            if (idJson == null)
                last.Remove("id");
            else
                last["id"] = JsonNode.Parse(idJson);

            AssertRejectedIds(doc, routes.Count, "non-blank string 'id'");
        }

        void AssertRejectedIds(JsonNode doc, int position, string diagnostic)
        {
            string input = Path.Combine(directory, "invalid-id.json");
            string output = Path.Combine(directory, "report.json");
            File.WriteAllText(input, doc.ToJsonString());

            Assert.Equal(2, Program.Main(new[] { input, "--report", output }));

            var report = Read(output);
            Assert.False((bool)report["passed"]);
            var goldenResult = report["golden"];
            string error = (string)goldenResult["error"];
            Assert.Contains($"route #{position}", error);
            Assert.Contains(diagnostic, error);
            Assert.Equal(Hash(File.ReadAllBytes(input)), (string)goldenResult["sha256"]);
            Assert.Equal(0, (int)goldenResult["planned"]);
            Assert.Empty(goldenResult["routes"].AsArray());
            Assert.Null(report["timing"]);
        }

        [Fact]
        public void SingleRouteGoldenFilePasses()
        {
            var doc = Read(golden);
            doc["routes"] = new JsonArray(doc["routes"][0].DeepClone());
            string input = Path.Combine(directory, "single.json");
            string output = Path.Combine(directory, "report.json");
            File.WriteAllText(input, doc.ToJsonString());

            Assert.Equal(0, Program.Main(new[] { input, "--report", output }));

            var report = Read(output);
            Assert.True((bool)report["passed"]);
            var goldenResult = report["golden"];
            Assert.Equal(1, (int)goldenResult["planned"]);
            Assert.Equal(0, (int)goldenResult["mismatches"]);
            Assert.Null(goldenResult["error"]);
            Assert.True((bool)Assert.Single(goldenResult["routes"].AsArray())["matches"]);
        }

        [Fact]
        public void GoldenWriteRejectsAnEmptyRouteListWithoutChangingInput()
        {
            string input = Path.Combine(directory, "empty.json");
            const string json = """{"routes":[]}""";
            File.WriteAllText(input, json);

            Assert.Equal(2, Program.Main(new[] { "--write-golden", input }));
            Assert.Equal(json, File.ReadAllText(input));
        }

        [Fact]
        public void GoldenWritePreservesInputWhenOneRouteCannotBePlanned()
        {
            var doc = Read(golden);
            var routes = doc["routes"].AsArray();
            routes[0]["lengthM"] = 123;
            routes[1]["to"] = new JsonArray(10_000_000, 10_000_000);
            string copy = Path.Combine(directory, "partial.json");
            File.WriteAllText(copy, doc.ToJsonString());
            byte[] before = File.ReadAllBytes(copy);

            Assert.Equal(2, Program.Main(new[] { "--write-golden", copy }));
            Assert.Equal(before, File.ReadAllBytes(copy));
            Assert.Equal(new[] { copy }, Directory.GetFiles(directory));
        }

        [Fact]
        public void GoldenWritePreservesInputForADifferentRegion()
        {
            var doc = Read(golden);
            doc["region"] = "synthetic-other-region";
            string input = Path.Combine(directory, "wrong-region.json");
            File.WriteAllText(input, doc.ToJsonString());
            byte[] before = File.ReadAllBytes(input);

            Assert.Equal(2, Program.Main(new[] { "--write-golden", input }));
            Assert.Equal(before, File.ReadAllBytes(input));
            Assert.Equal(new[] { input }, Directory.GetFiles(directory));
        }

        [Fact]
        public void GoldenWritePublishesAllRoutesAndTheResultPassesComparison()
        {
            var doc = Read(golden);
            var routes = doc["routes"].AsArray();
            routes[0]["lengthM"] = -1;
            routes[0]["costS"] = 9999;
            routes[^1]["lengthM"] = -1;
            string copy = Path.Combine(directory, "complete.json");
            string output = Path.Combine(directory, "report.json");
            File.WriteAllText(copy, doc.ToJsonString());

            Assert.Equal(0, Program.Main(new[] { "--write-golden", copy }));
            Assert.Equal(new[] { copy }, Directory.GetFiles(directory));
            Assert.Equal(0, Program.Main(new[] { copy, "--report", output }));

            var report = Read(output);
            Assert.Equal(routes.Count, (int)report["golden"]["planned"]);
            Assert.Equal(0, (int)report["golden"]["mismatches"]);
            Assert.True((bool)report["golden"]["routes"][0]["costMatches"]);
        }

        static byte[] DefaultGraphBytes() =>
            Resources.Load<TextAsset>(RouteGraph.ResourceFolder + Region + RouteGraph.ResourceSuffix).bytes;

        static JsonNode Read(string file) => JsonNode.Parse(File.ReadAllText(file));
        static string Hash(byte[] bytes) => Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();

        public void Dispose() => Directory.Delete(directory, recursive: true);
    }
}
