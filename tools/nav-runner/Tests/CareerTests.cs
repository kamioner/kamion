using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Game.Core.Navigation;
using Game.Editor.Build;
using Game.Gameplay;
using Game.UI.Navigation;
using Game.World.Streaming;
using UnityEngine;
using Xunit;
using Xunit.Abstractions;

namespace NavRunner.Tests
{
    public class CareerTests
    {
        readonly ITestOutputHelper output;
        public CareerTests(ITestOutputHelper output) => this.output = output;

        static string Project => Path.Combine(Application.dataPath, "_Project");
        static string Nav(string file) => Path.Combine(Project, "Gameplay", "Resources", "Nav", file);
        static NavTripsData Trips() => JsonUtility.FromJson<NavTripsData>(File.ReadAllText(Nav("cargo_trips.authored.json")));
        static CareerCatalog Career() => JsonUtility.FromJson<CareerCatalog>(File.ReadAllText(Nav("career.authored.json")));
        static TileGraph Graph() => TileGraph.FromJson(File.ReadAllText(Path.Combine(Project, "World", "Runtime",
            "Streaming", "Resources", TileGraph.ResourcePath + ".json")));

        static NavTripsData Extended()
        {
            var trips = Trips();
            Career().Extend(trips);
            return trips;
        }

        static List<NavTripData> Offers(NavTripsData catalog, string tile)
        {
            var result = new List<NavTripData>();
            catalog.OffersFrom(tile, "Empty", _ => true, result);
            return result;
        }

        static NavTrip Plan(NavTripData job, TileGraph graph, double x, double y, float heading = float.NaN)
        {
            var trip = new NavTrip(job, id =>
            {
                int i = graph.IndexOf(id);
                return i >= 0 ? (true, graph.Tiles[i].anchorX, graph.Tiles[i].anchorY) : (false, 0d, 0d);
            }, strict: true);
            Assert.False(trip.Failed, trip.FailReason);
            var limits = TruckLimits.Default;
            limits.WeightCt = (ushort)(job.grossKg / 10);
            trip.Truck = limits;
            trip.SetCurrent(job.tiles[0]);
            var first = graph.Tiles[graph.IndexOf(job.tiles[0])];
            for (int i = 0; i < job.tiles.Length + 2 && !trip.PlanDone; i++)
                trip.StepPlan(new Vector2((float)(x - first.anchorX), (float)(y - first.anchorY)), heading);
            Assert.True(trip.PlanDone && !trip.Failed, trip.FailReason);
            Assert.Equal(job.tiles.Length, trip.Compose(first.anchorX, first.anchorY));
            Assert.Equal(0, trip.RelaxedCount);
            return trip;
        }

        [Fact]
        public void EveryDrivableCourseHasANamedClient()
        {
            var career = Career();
            Assert.Equal(CareerCatalog.Schema, career.schema);
            Assert.Equal(career.clients.Length, career.clients.Select(c => c.id).Distinct().Count());
            foreach (var trip in Trips().trips.Where(t => t.surveyAccepted))
            {
                var client = career.Find(trip.companyId);
                Assert.False(string.IsNullOrWhiteSpace(client?.name), trip.id);
                Assert.False(string.IsNullOrWhiteSpace(client.about), trip.id);
            }
            Assert.Null(career.Find(null));
        }

        [Fact]
        public void DerivedCoursesPassTheCatalogValidator()
        {
            var catalog = Trips();
            int before = catalog.trips.Length;
            Career().Extend(catalog);
            Assert.Equal(before + 3, catalog.trips.Length); // two regular offers and the takeover
            Assert.Equal(new[] { "etap2-powrot-staly", "etap2-tam-staly", "przejmij-zestaw" },
                catalog.trips.Skip(before).Select(t => t.id).OrderBy(id => id, StringComparer.Ordinal));
            var errors = new List<string>();
            CargoCatalogValidator.Validate(catalog, new NavTripsData(), Graph(), errors.Add, _ => { });
            Assert.Empty(errors);
            // The base course keeps its own terms.
            Assert.Equal(25100, catalog.Find("etap2-tam").agreedGrosz);
            Assert.False(catalog.Find("etap2-tam").regular);
        }

        [Fact]
        public void RegularOffersPayMoreAndHaveALegalRouteAtFullWeight()
        {
            var catalog = Extended();
            var graph = Graph();
            foreach (var offer in Career().regularOffers)
            {
                var trip = catalog.Find(offer.id);
                var source = catalog.Find(offer.basedOn);
                Assert.True(trip.regular && trip.agreedGrosz > source.agreedGrosz && trip.grossKg <= trip.maxGrossKg);
                var plan = Plan(trip, graph, trip.pickupX, trip.pickupY);
                output.WriteLine($"{trip.id}: {plan.Combined.Length:F0} m, {trip.AgreedPln} PLN");
                Assert.InRange(plan.Combined.Length, 9500, 11500);
            }
        }

        [Fact]
        public void TakeoverStartsTheFirstCourseInTheYard()
        {
            var takeover = Assert.Single(Career().takeovers);
            Assert.True(takeover.enabled);
            Assert.NotNull(Extended().Find(takeover.id));
            using var first = System.Text.Json.JsonDocument.Parse(File.ReadAllText(Nav("first_course.authored.json")));
            Assert.Equal(takeover.id, first.RootElement.GetProperty("courseId").GetString());

            var full = Trips().Find(takeover.basedOn);
            var trip = CareerCatalog.Shorten(Trips(), takeover);
            Assert.Equal((773660.0, 586474.0, 41f), (trip.startX, trip.startY, trip.startYawDeg));
            Assert.Equal((trip.startX, trip.startY), (trip.pickupX, trip.pickupY));
            Assert.True(trip.AtPickup("dw678-03", trip.startX, trip.startY));
            Assert.Equal(new[] { "dw678-03", "dw678-02", "dw678-01", "dw669-wiadukt" }, trip.tiles);
            Assert.Equal(3, trip.joins.Length);
            Assert.Equal((full.dockX, full.dockY, full.dockYawRad), (trip.dockX, trip.dockY, trip.dockYawRad));
            Assert.Equal((full.reverseX, full.reverseY), (trip.reverseX, trip.reverseY));
            Assert.Equal(7, full.tiles.Length);

            // Length along the real route graph, not between seam points.
            var length = Plan(trip, Graph(), trip.startX, trip.startY, trip.startYawDeg).Combined.Length;
            output.WriteLine($"{trip.id}: {length:F0} m, {trip.AgreedPln} PLN");
            Assert.InRange(length, 5250, 5350);

            var catalog = Extended();
            var errors = new List<string>();
            CargoCatalogValidator.Validate(catalog, new NavTripsData(), Graph(), errors.Add, _ => { });
            Assert.Empty(errors);
            Assert.Contains(Offers(catalog, "dw678-03"), offer => offer.id == takeover.id);
        }

        [Fact]
        public void AfterTheFirstCourseTheWayBackIsNextDoor()
        {
            var catalog = Extended();
            var ledger = new Ledger();
            var progress = ledger.Progress(catalog);
            var done = catalog.Find("etap2-powrot");
            var open = Offers(catalog, done.goalTile).Where(progress.IsOpen);
            // The tractor stands in front of the docked trailer.
            var next = NextCourse.Pick(open, done.dockX, done.dockY, out double metres);
            Assert.Equal("etap2-tam", next.id);
            Assert.InRange(metres, 28, 60);
            Assert.True(NextCourse.IsWayBack(done, next));
            Assert.False(NextCourse.IsWayBack(catalog.Find("dw669-palety"), next));
            Assert.Null(NextCourse.Pick(Offers(catalog, done.goalTile), done.dockX + 5000, done.dockY, out _));
        }

        [Fact]
        public void TenCoursesOpenBothRegularOffers()
        {
            var catalog = Extended();
            var ledger = new Ledger();
            var taken = new List<string>();
            var trip = catalog.Find("etap2-powrot");
            for (int i = 0; i < 10; i++)
            {
                taken.Add(trip.id);
                ledger.Pay(trip);
                var progress = ledger.Progress(catalog);
                trip = NextCourse.Pick(Offers(catalog, trip.goalTile).Where(progress.IsOpen), trip.goalX, trip.goalY, out _);
                Assert.NotNull(trip);
            }
            output.WriteLine(string.Join(" ", taken) + "  " + ledger.Balance);
            Assert.Equal(new[]
            {
                "etap2-powrot", "etap2-tam", "etap2-powrot", "etap2-tam", "etap2-powrot", "etap2-tam",
                "etap2-powrot-staly", "etap2-tam-staly", "etap2-powrot-staly", "etap2-tam-staly"
            }, taken);
        }

        [Fact]
        public void AbandonedCoursesDoNotCountForAClient()
        {
            var catalog = Extended();
            var ledger = new Ledger();
            var trip = catalog.Find("etap2-powrot");
            ledger.Pay(trip);
            ledger.Pay(trip);
            ledger.Abandon(trip);
            Assert.Equal(2, ledger.Progress(catalog).Paid(trip.companyId));
            Assert.False(ledger.Progress(catalog).IsOpen(catalog.Find("etap2-powrot-staly")));
            ledger.Pay(trip);
            Assert.True(ledger.Progress(catalog).IsOpen(catalog.Find("etap2-powrot-staly")));
            Assert.False(ledger.Progress(catalog).IsOpen(catalog.Find("etap2-tam-staly")));
        }

        [Fact]
        public void ClientRemembersTheLastSettlementButRouteRequiresTwoFullTrips()
        {
            var catalog = Trips();
            var career = Career();
            career.takeovers[0].enabled = true;
            career.Extend(catalog);
            var ledger = new Ledger();
            var outbound = catalog.Find("etap2-tam");
            var full = catalog.Find("etap2-powrot");
            var shortTrip = catalog.Find("przejmij-zestaw");
            var regular = catalog.Find("etap2-powrot-staly");
            (decimal? lastPayment, decimal? bonus) History(NavTripData job) =>
                ledger.Progress(catalog).OfferHistory(job, career);
            Assert.Null(History(full).lastPayment);
            ledger.Pay(shortTrip);
            ledger.Pay(outbound);
            Assert.Equal(120m, History(full).lastPayment);
            ledger.Pay(full);
            ledger.Abandon(shortTrip);
            Assert.Equal(246m, History(full).lastPayment);
            Assert.Null(History(full).bonus);
            Assert.Null(History(regular).bonus);
            ledger.Pay(full);
            Assert.Equal(30m, History(full).bonus);
            Assert.Equal(30m, History(regular).bonus);
            Assert.Null(History(shortTrip).bonus);
            Assert.Null(History(outbound).bonus);
            ledger.Pay(regular);
            ledger.Pay(outbound);
            ledger.Abandon(full);
            Assert.Equal(295m, History(full).lastPayment);
            Assert.Equal(251m, History(outbound).lastPayment);
            Assert.Equal(30m, History(outbound).bonus);
        }

        sealed class Ledger
        {
            readonly DeliveryLedger file = new DeliveryLedger(Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"), "deliveries.bin"));
            DeliveryLedger.Snapshot Read()
            {
                try { return file.Read(); }
                catch (FileNotFoundException) { file.Abandon(file.Accept("none", 0)); return file.Read(); }
            }
            public decimal Balance => Read().Balance;
            public void Pay(NavTripData trip) => file.ConfirmUnload(file.Accept(trip.id, 0), trip.AgreedPln);
            public void Abandon(NavTripData trip) => file.Abandon(file.Accept(trip.id, 0));
            public CareerProgress Progress(NavTripsData catalog) => new CareerProgress(Read(), catalog.trips, 3);
        }

        // ---- from "Biorę" to the accepted course ----

        static NextCourse Taken()
        {
            var course = new NextCourse();
            Assert.False(course.Take());
            course.Offer("job");
            Assert.True(course.Take());
            Assert.False(course.Take());
            return course;
        }

        [Fact]
        public void PickupRetryKeepsMemoryChoiceButTheNextOfferDefaultsToGps()
        {
            var course = new NextCourse();
            course.Offer("job");
            Assert.True(course.Take(true));
            Assert.Equal(NextCourse.Command.Scan, course.Tick(0, 0, 1, false, false, null));
            course.Interrupt();
            Assert.Equal(NextCourse.Command.Scan, course.Tick(0, 0, 1, false, false, null));
            Assert.Equal(NextCourse.Command.CancelScan, course.Tick(0, 0, 1, false, false, null));
            Assert.True(course.Take());
            Assert.Equal(NextCourse.Command.Scan, course.Tick(0, 0, 1, false, false, null));
            Assert.Equal(NextCourse.Command.Request, course.Tick(0, 0, 1, false, true, null));
            Assert.True(course.FromMemory);
            course.Offer("job");
            Assert.True(course.Take());
            Assert.False(course.FromMemory);
        }

        [Fact]
        public void RequestsOnlyWhenTheRigStandsAtThePickup()
        {
            var course = Taken();
            Assert.Equal(NextCourse.Command.None, course.Tick(12, 0, 5, false, false, null));
            Assert.Equal(NextCourse.Step.Drive, course.Current);
            Assert.Equal(NextCourse.Command.None, course.Tick(-1, 2, 5, false, false, null));
            Assert.Equal(NextCourse.Step.Stop, course.Current);
            Assert.Equal(NextCourse.Command.None, course.Tick(-1, 0, 0.6f, false, false, null));
            Assert.Equal(NextCourse.Command.Scan, course.Tick(-1, 0, 0.6f, false, false, null));
            Assert.Equal(NextCourse.Command.None, course.Tick(-1, 0, 0.02f, true, false, null));
            Assert.Equal(NextCourse.Command.Request, course.Tick(-1, 0, 0.02f, true, true, null));
            Assert.Equal(NextCourse.Command.None, course.Tick(-1, 0, 0.02f, false, true, "job"));
            Assert.Equal(NextCourse.Step.Accepted, course.Current);
        }

        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void ARefusalWaitsForThePlayer(bool listed)
        {
            var course = Taken();
            Assert.Equal(NextCourse.Command.Scan, course.Tick(0, 0, 1, false, false, null));
            if (listed) Assert.Equal(NextCourse.Command.Request, course.Tick(0, 0, 1, false, true, null));
            Assert.Equal(NextCourse.Command.CancelScan, course.Tick(0, 0, 1, false, listed, null));
            Assert.Equal(NextCourse.Step.Refused, course.Current);
            for (int i = 0; i < 100; i++) Assert.Equal(NextCourse.Command.None, course.Tick(0, 0, 1, false, false, null));
            Assert.True(course.Take());
            Assert.Equal(NextCourse.Command.Scan, course.Tick(0, 0, 1, false, false, null));
        }

        [Fact]
        public void MovingOrOpeningTheMapStopsTheCheck()
        {
            var course = Taken();
            course.Tick(0, 0, 1, false, false, null);
            Assert.Equal(NextCourse.Command.CancelScan, course.Tick(0, 1, 0.02f, true, false, null));
            Assert.Equal(NextCourse.Step.Drive, course.Current);
            Assert.Equal(NextCourse.Command.Scan, course.Tick(0, 0, 1, false, false, null));
            course.Interrupt();
            Assert.Equal(NextCourse.Command.None, course.Tick(0, 0, 0.5f, false, true, null));
        }
    }
}
