using System;
using System.Collections.Generic;
using System.IO;
using Game.Editor.Build;
using Game.UI.Navigation;
using Game.World.Streaming;
using UnityEngine;
using Xunit;
using Xunit.Abstractions;

namespace NavRunner.Tests
{
    public class CargoCatalogValidatorTests
    {
        readonly ITestOutputHelper output;

        public CargoCatalogValidatorTests(ITestOutputHelper output) => this.output = output;

        [Fact]
        public void CargoCatalogReportsEveryBrokenFieldInOnePass()
        {
            var catalog = Fixture();
            catalog.trips[0].pickupY = double.NaN;
            catalog.trips[0].goalX = 171;
            catalog.trips[1].joins[0].side = "NW";
            catalog.trips[1].joins[0].to = "wrong-tile";
            catalog.trips[1].joins[0].x = double.PositiveInfinity;
            catalog.trips[1].joins[0].y = -1;

            var (errors, pending) = Validate(catalog);
            foreach (var message in errors) output.WriteLine($"ERROR {message}");
            Assert.Empty(pending);
            Assert.Collection(errors,
                message => Assert.StartsWith("trips[0] (Cargo).pickupY:", message),
                message => Assert.StartsWith("trips[0] (Cargo).goalX/goalY:", message),
                message => Assert.StartsWith("trips[1] (cargo).id:", message),
                message => Assert.StartsWith("trips[1] (cargo).joins[0].to:", message),
                message => Assert.StartsWith("trips[1] (cargo).joins[0].side:", message),
                message => Assert.StartsWith("trips[1] (cargo).joins[0].x:", message),
                message => Assert.StartsWith("trips[1] (cargo).joins[0].y:", message));
        }

        [Fact]
        public void ValidCatalogPassesAndSharesTheOrdinaryDestinationNamespace()
        {
            var catalog = Fixture();
            catalog.trips[1].id = "OtherCargo";
            Assert.Empty(Validate(catalog).errors);
            var ordinary = new NavTripsData { trips = new[] { new NavTripData { id = "othErcargo" } } };
            Assert.StartsWith("trips[1] (OtherCargo).id:", Assert.Single(Validate(catalog, ordinary).errors));
        }

        [Theory]
        [InlineData("Cargo24t", true)]
        [InlineData("Gross40t", true)]
        [InlineData("Empty", true)]
        [InlineData("Cargo24T", false)]
        [InlineData("Unknown", false)]
        [InlineData(" Cargo24t ", false)]
        [InlineData("1", false)]
        [InlineData("Cargo24t, Gross40t", false)]
        [InlineData("", false)]
        [InlineData(" ", false)]
        [InlineData(null, false)]
        public void CargoCatalogRequiresAnExactPresetName(string preset, bool valid)
        {
            var catalog = Fixture();
            catalog.trips = new[] { Trip("preset-check") };
            catalog.trips[0].cargoPreset = preset;

            var (errors, pending) = Validate(catalog);
            output.WriteLine($"Preset {System.Text.Json.JsonSerializer.Serialize(preset)}: {errors.Count} errors, {pending.Count} pending");
            foreach (var message in errors) output.WriteLine($"ERROR {message}");
            Assert.Empty(pending);
            if (valid) Assert.Empty(errors);
            else Assert.StartsWith("trips[0] (preset-check).cargoPreset:", Assert.Single(errors));
        }

        [Fact]
        public void DraftWithMissingPresetStillReportsAnError()
        {
            var catalog = Fixture();
            catalog.trips = new[] { Trip("draft") };
            catalog.trips[0].surveyAccepted = false;
            catalog.trips[0].cargoPreset = null;

            var (errors, pending) = Validate(catalog);
            Assert.Empty(pending);
            Assert.StartsWith("trips[0] (draft).cargoPreset:", Assert.Single(errors));
        }

        [Fact]
        public void KnownTilesRequireCorrectSharedEdgeAndDirection()
        {
            var catalog = Fixture();
            catalog.trips[1].id = "OtherCargo";
            catalog.trips[0].joins[0].side = "W";
            catalog.trips[0].joins[0].x = 110;
            var (errors, _) = Validate(catalog);
            Assert.Collection(errors,
                message => Assert.StartsWith("trips[0] (Cargo).joins[0].side:", message),
                message => Assert.StartsWith("trips[0] (Cargo).joins[0].x/y:", message));

            catalog.trips[0].tiles[0] = "isolated";
            catalog.trips[0].joins[0].from = "isolated";
            catalog.trips[0].pickupY = 250;
            Assert.StartsWith("trips[0] (Cargo).joins[0].from/to:", Assert.Single(Validate(catalog).errors));
        }

        [Fact]
        public void DraftCanOmitSurveyButCannotSupplyBrokenSeams()
        {
            var catalog = Fixture();
            var draft = catalog.trips[0];
            catalog.trips = new[] { draft };
            draft.surveyAccepted = false;
            draft.joins = Array.Empty<NavTripJoin>();
            draft.tiles[0] = "planned";
            draft.pickupX = draft.pickupY = draft.goalX = draft.goalY = draft.pickupRadiusM = 0;
            var (errors, pending) = Validate(catalog);
            Assert.Empty(errors);
            Assert.Equal(5, pending.Count);

            draft.surveyAccepted = true;
            var accepted = Validate(catalog);
            Assert.Empty(accepted.pending);
            Assert.Equal(pending, accepted.errors);

            draft.surveyAccepted = false;
            draft.joins = new[] { new NavTripJoin { from = "wrong", to = "east", side = "?", x = 0, y = 0 } };
            Assert.Equal(4, Validate(catalog).errors.Count);
        }

        [Fact]
        public void RepositoryCatalogPassesWithReportedPendingSurvey()
        {
            string project = Path.Combine(Application.dataPath, "_Project");
            string nav = Path.Combine(project, "Gameplay", "Resources", "Nav");
            string graph = Path.Combine(project, "World", "Runtime", "Streaming", "Resources", TileGraph.ResourcePath + ".json");
            var cargo = Read<NavTripsData>(Path.Combine(nav, "cargo_trips.authored.json"));
            var ordinary = Read<NavTripsData>(Path.Combine(nav, "nav_trips.json"));
            var errors = new List<string>();
            var pending = new List<string>();
            CargoCatalogValidator.Validate(cargo, ordinary, TileGraph.FromJson(File.ReadAllText(graph)), errors.Add, pending.Add);
            output.WriteLine($"{cargo.trips.Length} trips, {errors.Count} errors, {pending.Count} pending");
            foreach (var message in errors) output.WriteLine($"ERROR {message}");
            foreach (var message in pending) output.WriteLine($"PENDING {message}");
            Assert.NotEmpty(cargo.trips);
            Assert.Empty(errors);
        }

        static T Read<T>(string path) => JsonUtility.FromJson<T>(File.ReadAllText(path));

        static (List<string> errors, List<string> pending) Validate(NavTripsData catalog, NavTripsData ordinary = null)
        {
            var graph = new TileGraph(new TileGraphData
            {
                tiles = new[]
                {
                    new TileData
                    {
                        id = "west", xmin = 100, ymin = 100, xmax = 120, ymax = 120,
                        neighbors = new[] { new NeighborData { id = "east", side = "E" } }
                    },
                    new TileData { id = "east", xmin = 120, ymin = 100, xmax = 140, ymax = 120 },
                    new TileData { id = "isolated", xmin = 100, ymin = 240, xmax = 120, ymax = 260 }
                }
            });
            var errors = new List<string>();
            var pending = new List<string>();
            CargoCatalogValidator.Validate(catalog, ordinary ?? new NavTripsData(), graph, errors.Add, pending.Add);
            return (errors, pending);
        }

        static NavTripsData Fixture() => new NavTripsData
        {
            schema = "truck-sim-pl/cargo-trips/1",
            trips = new[] { Trip("Cargo"), Trip("cargo") }
        };

        static NavTripData Trip(string id) => new NavTripData
        {
            id = id, surveyAccepted = true, cargoPreset = "Cargo24t", tiles = new[] { "west", "east" }, goalTile = "east",
            pickupX = 110, pickupY = 110, pickupRadiusM = 5, goalX = 130, goalY = 110,
            joins = new[] { new NavTripJoin { from = "west", to = "east", side = "E", x = 120, y = 110 } }
        };
    }
}
