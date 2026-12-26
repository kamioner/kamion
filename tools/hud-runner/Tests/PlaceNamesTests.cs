using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Text.RegularExpressions;
using Game.UI.Skins;
using Xunit;

namespace HudRunner.Tests
{
    /// <summary>No internal id may reach the player: tiles, courses, presets and clients.</summary>
    public class PlaceNamesTests
    {
        static string Assets([CallerFilePath] string file = null) =>
            Path.GetFullPath(Path.Combine(Path.GetDirectoryName(file), "../../../game/Assets/_Project"));
        static string Nav => Path.Combine(Assets(), "Gameplay/Resources/Nav");
        static JsonElement Read(string path) => JsonDocument.Parse(File.ReadAllText(path)).RootElement;
        static readonly PlaceNamesData Data = JsonSerializer.Deserialize<PlaceNamesData>(
            File.ReadAllText(Path.Combine(Nav, "place_names.authored.json")), new JsonSerializerOptions { IncludeFields = true });
        static readonly PlaceNames Names = new PlaceNames(Data);
        static IEnumerable<JsonElement> Trips(string file) => Read(Path.Combine(Nav, file)).GetProperty("trips").EnumerateArray();

        static HashSet<string> Tiles()
        {
            var ids = Directory.GetFiles(Path.Combine(Assets(), "UI/Resources/CabDisplay/Nav"), "*.bytes")
                .Select(Path.GetFileNameWithoutExtension).Where(id => !id.EndsWith("_route")).ToHashSet();
            foreach (var region in Read(Path.Combine(Assets(), "Gameplay/Resources/Regions/region_catalog.json")).GetProperty("regions").EnumerateArray())
                ids.Add(region.GetProperty("id").GetString());
            foreach (var trip in Trips("cargo_trips.authored.json").Concat(Trips("nav_trips.json")))
                foreach (var tile in trip.GetProperty("tiles").EnumerateArray()) ids.Add(tile.GetString());
            return ids;
        }

        [Fact]
        public void EveryTileHasAReadableName()
        {
            Assert.Equal(PlaceNames.Schema, Data.schema);
            var tiles = Tiles();
            Assert.True(tiles.Count > 100);
            foreach (var id in tiles)
            {
                Assert.True(Names.Knows(id), id + ": add a name to place_names.authored.json");
                Assert.False(PlaceNames.LooksRaw(Names.Place(id)), id + " → " + Names.Place(id));
            }
        }

        [Fact]
        public void EveryCourseCardIsReadable()
        {
            var ids = Tiles();
            foreach (var trip in Trips("cargo_trips.authored.json"))
            {
                string id = trip.GetProperty("id").GetString();
                string client = trip.TryGetProperty("companyId", out var company) ? company.GetString() : null;
                var tiles = trip.GetProperty("tiles").EnumerateArray().Select(t => t.GetString()).ToArray();
                var card = CourseCard.Job(trip.GetProperty("label").GetString(), Names.Place(tiles[0]), Names.Place(tiles[^1]), "24 t ładunku",
                    DispatchClient.Label(Names.Client(client), client), ReceiptMoney.Amount(246m), "10,1 km, ok. 10 min");
                Check(card, ids, id);
                Assert.True(card.Heading != "Zlecenie przewozu" && card.From.Length > 0 && card.To.Length > 0, id);
            }
            foreach (var trip in Trips("nav_trips.json"))
                Check(CourseCard.Route(trip.GetProperty("label").GetString(), "Tykocin", Names.Place(trip.GetProperty("goalTile").GetString())), ids, "route");
        }

        static void Check(CourseCard card, HashSet<string> ids, string id)
        {
            foreach (var text in card.Texts)
            {
                Assert.False(PlaceNames.LooksRaw(text), id + ": " + text);
                Assert.DoesNotContain("brak danych", text);
                Assert.DoesNotContain(ids, tile => tile.Contains('-') && text.Contains(tile));
            }
        }

        [Theory]
        [InlineData("ETAP2-POWROT")]
        [InlineData("etap2-powrot")]
        [InlineData("Dw678 06")]
        [InlineData("Dw669 wiadukt")]
        [InlineData("dw678-06")]
        [InlineData("DK65 w stronę Moniek 02")]
        [InlineData("Podlasie 063-107")]
        [InlineData("Cargo24t")]
        [InlineData("Klient: zaklad_wiadukt")]
        public void RawIdsAreRecognised(string text) => Assert.True(PlaceNames.LooksRaw(text));

        [Theory]
        [InlineData("Białystok, Dojlidy-Kolonia")]
        [InlineData("Baza warsztatowo-magazynowa przy DK65")]
        [InlineData("Tołcze i Markowszczyzna (DW678)")]
        [InlineData("24 t ładunku")]
        [InlineData("10,1 km, ok. 10 min")]
        public void PolishNamesAreNotRaw(string text) => Assert.False(PlaceNames.LooksRaw(text));

        [Fact]
        public void UnknownIdsNeverShow()
        {
            Assert.Equal(PlaceNames.Unknown, Names.Place("dw999-01"));
            Assert.Null(Names.Client("zaklad-nowy"));
            Assert.Equal("Tykocin", CourseCard.Route("dw999-01", "", "Tykocin").Row);
            var card = CourseCard.Job("etap9-tam", "Tykocin", "Mońki", "24 t ładunku", null, null);
            Assert.All(card.Texts, t => Assert.False(PlaceNames.LooksRaw(t), t));
        }

        [Fact]
        public void CardSaysWhatFromWhereAndForHowMuch()
        {
            var card = CourseCard.Job("Opakowania zwrotne · zakład przy DW678 → magazyn przy węźle Wiadukt",
                Names.Place("dw678-06"), Names.Place("dw669-wiadukt"), "24 t ładunku", "", ReceiptMoney.Amount(246m), "10,1 km, ok. 10 min");
            Assert.Equal("Opakowania zwrotne", card.Heading);
            Assert.Equal("Zakład przy DW678, Tołcze i Markowszczyzna", card.From);
            Assert.Equal("Magazyn przy węźle Wiadukt, Białystok", card.To);
            Assert.Equal("246 zł", card.Amount);
            Assert.Equal("Opakowania zwrotne → magazyn przy węźle Wiadukt", card.Row);
            Assert.Equal("12,34 zł", ReceiptMoney.Amount(12.34m));
            Assert.Equal("Magazyn przy węźle Wiadukt", CourseCard.Destination("Palety · a → magazyn przy węźle Wiadukt"));
        }

        [Fact]
        public void CourseEstimateIncludesOnlyRemainingYardTime()
        {
            const string job = "przejmij-zestaw";
            Assert.Equal(15, CoursePreview.MinutesLeft(job, 334));
            Assert.Equal(3, CoursePreview.MinutesLeft(job, 0));
            Assert.Equal(1, CoursePreview.MinutesLeft(job, 0, 121));
            Assert.Equal(0, CoursePreview.MinutesLeft(job, 0, 300));
            Assert.Equal(CoursePreview.MinutesLeft("etap2-powrot", 589),
                CoursePreview.MinutesLeft("etap2-powrot-staly", 589));
        }

        [Fact]
        public void RouteMapFitsAndKeepsNorthUp()
        {
            var preview = new CoursePreview { id = "etap2-powrot", lengthM = 10135, seconds = 590, route = new[] { 769698, 584231, 775698, 587231 } };
            Assert.Equal("10,1 km, ok. 33 min", preview.Text);
            Assert.Equal(590, preview.seconds);
            Assert.Equal("1,0 km, ok. 5 min", new CoursePreview { lengthM = 1000, seconds = 60 }.Text);
            Assert.Equal("5,7 km, ok. 16 min", new CoursePreview { id = "przejmij-zestaw", lengthM = 5730, seconds = 350 }.Text);
            Assert.Equal("5,7 km", new CoursePreview { lengthM = 5730 }.Text);
            var (scale, dx, dy) = preview.Fit(700, 400, 50);
            Assert.InRange(769698 * (double)scale + dx, 49, 51);
            Assert.InRange(775698 * (double)scale + dx, 649, 651);
            Assert.True(dy - 584231 * (double)scale > dy - 587231 * (double)scale, "north is up");
        }

        /// <summary>The labels of the skins, except names set by code, must not hold technical words either.</summary>
        [Fact]
        public void MenuTemplateHasNoTesterWords()
        {
            string uxml = File.ReadAllText(Path.Combine(Assets(), "UI/Skins/Resources/Skins/dysp/MainMenu/menu.uxml"));
            foreach (Match text in Regex.Matches(uxml, "text=\"([^\"]*)\""))
                Assert.DoesNotMatch("(?i)etap|test|wersja|region|FPS", text.Groups[1].Value);
        }
    }
}
