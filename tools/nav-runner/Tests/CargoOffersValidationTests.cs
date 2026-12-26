using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using Game.Core.Navigation;
using Game.UI.Navigation;
using UnityEngine;
using Xunit;
using Xunit.Abstractions;

namespace NavRunner.Tests
{
    public class CargoOffersValidationTests
    {
        readonly ITestOutputHelper _out;
        public CargoOffersValidationTests(ITestOutputHelper output) => _out = output;

        static string Root => Path.GetFullPath(Path.Combine(Application.dataPath, "..", ".."));

        [Fact]
        public void RouteAssetsHaveUnityGuids()
        {
            string folder = Path.Combine(Application.dataPath, "_Project", "UI", "Resources", "CabDisplay", "Nav");
            var paths = Directory.GetFiles(folder, "*_route.bytes.meta");
            Assert.NotEmpty(paths);
            var ids = new HashSet<Guid>();
            foreach (var path in paths)
            {
                string line = File.ReadLines(path).Single(l => l.StartsWith("guid: ", StringComparison.Ordinal));
                Assert.True(Guid.TryParseExact(line.Substring(6), "N", out var guid) && guid != Guid.Empty, path);
                Assert.True(ids.Add(guid), "Duplicate GUID in " + path);
            }
        }

        internal static NavTripsData LoadCatalog()
        {
            string path = Path.Combine(Root, "game", "Assets", "_Project", "Gameplay", "Resources", "Nav", "cargo_trips.authored.json");
            return JsonUtility.FromJson<NavTripsData>(File.ReadAllText(path));
        }

        internal static Dictionary<string, (double ax, double ay)> LoadAnchors()
        {
            var dict = new Dictionary<string, (double, double)>(StringComparer.OrdinalIgnoreCase);
            string regDir = Path.Combine(Root, "Data", "Regions");
            foreach (var dir in Directory.GetDirectories(regDir))
            {
                string ry = Path.Combine(dir, "region.yaml");
                if (!File.Exists(ry)) continue;
                string id = Path.GetFileName(dir);
                double ax = 0, ay = 0;
                bool inOrigin = false, hasX = false, hasY = false;
                foreach (var raw in File.ReadAllLines(ry))
                {
                    if (!raw.StartsWith(" ") && !raw.StartsWith("\t"))
                        inOrigin = raw.TrimStart().StartsWith("origin:");
                    else if (inOrigin)
                    {
                        var t = raw.Trim();
                        if (t.StartsWith("x:") && double.TryParse(t.Substring(2).Trim(), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out ax)) hasX = true;
                        if (t.StartsWith("y:") && double.TryParse(t.Substring(2).Trim(), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out ay)) hasY = true;
                    }
                }
                if (hasX && hasY) dict[id] = (ax, ay);
            }
            return dict;
        }

        static bool HasRouteGraph(string tileId)
        {
            return File.Exists(Path.Combine(Root, "game", "Assets", "_Project", "UI", "Resources", "CabDisplay", "Nav", tileId + "_route.bytes"));
        }

        [Theory]
        [InlineData("etap5-tam")]
        [InlineData("etap5-powrot")]
        public void KorycinRoadRouteDoesNotQualifyTheWarehouseYard(string id)
        {
            var job = LoadCatalog().trips.Single(t => t.id == id);
            var anchors = LoadAnchors();
            var trip = new NavTrip(job, tile => (true, anchors[tile].ax, anchors[tile].ay), strict: true);
            Assert.False(trip.Failed, trip.FailReason);
            var limits = TruckLimits.Default;
            limits.WeightCt = 3850; // Cargo24t: tractor + trailer + load
            trip.Truck = limits;
            trip.SetCurrent(job.tiles[0]);
            var a = anchors[job.tiles[0]];
            var start = new Vector2((float)(job.pickupX - a.ax), (float)(job.pickupY - a.ay));
            bool done = false;
            for (int i = 0; i < job.tiles.Length + 2 && !done; i++)
                done = trip.StepPlan(start, float.NaN);
            Assert.True(done);
            Assert.False(trip.Failed, trip.FailReason);
            Assert.Equal(job.tiles.Length, trip.Compose(a.ax, a.ay));
            Assert.Equal(0, trip.RelaxedCount);
            _out.WriteLine($"{id}: {trip.Combined.Length:F3} m");
            Assert.False(job.surveyAccepted);
        }

        [Fact]
        public void AtLeastFiveOffersPassDeliveryQualificationAndStrictNavTrip()
        {
            var catalog = LoadCatalog();
            Assert.Equal(13, catalog.trips.Length);
            var anchors = LoadAnchors();
            var accepted = catalog.trips.Where(t => t.surveyAccepted).ToList();
            Assert.True(accepted.Count >= 5, $"Expected >= 5 accepted offers, got {accepted.Count}");

            // Stages 3-6 must stay unaccepted until both access and yards are verified
            foreach (var t in catalog.trips.Where(x => x.stage >= 3))
                Assert.False(t.surveyAccepted, $"{t.id} (stage {t.stage}) must stay surveyAccepted=false");

            var distances = new Dictionary<string, double>();
            var failures = new List<string>();
            var eligible = new List<NavTripData>();

            foreach (var job in accepted)
            {
                // 1. Check DeliveryAvailable + QualifyOffers (at pickup, right preset, all built tiles present)
                Assert.True(catalog.DeliveryAvailable(job, job.tiles[0], HasRouteGraph), $"{job.id}: DeliveryAvailable failed");
                string status = catalog.QualifyOffers(HasRouteGraph, true, job.tiles[0], job.pickupX, job.pickupY, job.cargoPreset, eligible);
                Assert.True(eligible.Contains(job), $"{job.id}: not in QualifyOffers (status={status})");

                // 2. Check all settlement/manoeuvre terms (same checks as DeliveryDockAdapter + ValidDeliveryTerms)
                Assert.True(job.agreedGrosz > 0, $"{job.id}: agreedGrosz <= 0");
                Assert.True(job.grossKg > 24000 && job.grossKg <= job.maxGrossKg, $"{job.id}: invalid grossKg/maxGrossKg");
                Assert.False(string.IsNullOrWhiteSpace(job.companyId), $"{job.id}: empty companyId");
                Assert.False(string.IsNullOrWhiteSpace(job.gateId), $"{job.id}: empty gateId");
                Assert.True(job.dockX > 0 && job.dockY > 0, $"{job.id}: dockXY missing");
                Assert.True(job.dockYawMeasured && !double.IsNaN(job.dockYawRad) && !double.IsInfinity(job.dockYawRad), $"{job.id}: dockYaw invalid");
                Assert.True(job.dockWidthM > 2.55, $"{job.id}: dockWidthM ({job.dockWidthM}) must enclose 2.55 m trailer");
                Assert.True(job.dockLengthM > 13.60, $"{job.id}: dockLengthM ({job.dockLengthM}) must enclose 13.60 m trailer");
                Assert.True(job.pickupRadiusM > 0, $"{job.id}: pickupRadiusM <= 0");

                // 3. Plan every leg with STRICT NavTrip using real *_route.bytes and real vehicle mass (WeightCt)
                var trip = new NavTrip(job, id => anchors.TryGetValue(id, out var a) ? (true, a.ax, a.ay) : (false, 0d, 0d), strict: true);
                if (trip.Failed)
                {
                    failures.Add($"{job.id}: ctor: {trip.FailReason}");
                    _out.WriteLine($"FAIL {job.id,-18} ctor: {trip.FailReason}");
                    continue;
                }
                trip.SetCurrent(job.tiles[0]);
                trip.Truck = new TruckLimits
                {
                    HeightCm = 400,
                    WeightCt = (ushort)Math.Ceiling(job.grossKg / 10.0),
                };
                var a0 = anchors[job.tiles[0]];
                var startLocal = new Vector2((float)(job.pickupX - a0.ax), (float)(job.pickupY - a0.ay));
                bool done = false;
                for (int step = 0; step < job.tiles.Length + 2; step++)
                {
                    done = trip.StepPlan(startLocal, float.NaN);
                    if (done) break;
                }
                if (!done || trip.Failed)
                {
                    int failIdx = Array.FindIndex(trip.Legs, l => l.Status != PlanStatus.Ok);
                    string detail = failIdx >= 0
                        ? $"leg[{failIdx}]={trip.Legs[failIdx].RegionId} status={trip.Legs[failIdx].Status}"
                        : trip.FailReason;
                    failures.Add($"{job.id}: {trip.FailReason} ({detail})");
                    _out.WriteLine($"FAIL {job.id,-18} {trip.FailReason} | {detail}");
                    continue;
                }
                int composed = trip.Compose(a0.ax, a0.ay);
                Assert.Equal(job.tiles.Length, composed);
                double lenM = trip.Combined.Length;
                Assert.True(lenM > 1000.0, $"{job.id}: suspiciously short route {lenM:F1} m");
                distances[job.id] = Math.Round(lenM, 1);
                _out.WriteLine($"OK   {job.id,-18} legs={composed,2} len={lenM,8:F1} m ({lenM / 1000.0:F2} km) agreed={job.AgreedPln:F2} PLN gross={job.grossKg} kg dock=({job.dockX:F2},{job.dockY:F2}) yaw={job.dockYawRad:F4} rad");

                // 4. Strict mass rejection: +10 kg above maxGrossKg must fail planning
                var heavier = trip.Truck;
                heavier.WeightCt = (ushort)(Math.Ceiling(job.maxGrossKg / 10.0) + 1);
                trip.ReplanRemaining(heavier);
                Assert.True(trip.StepPlan(startLocal, float.NaN));
                Assert.True(trip.Failed, $"{job.id}: heavier truck above maxGrossKg must be rejected");
            }

            Assert.True(failures.Count == 0, "Failures:\n" + string.Join("\n", failures));

            // Dump measured A* distances for reproducible D102 pricing update
            string distFile = Path.Combine(Root, "artifacts", "codex-petla-oferty-s25", "measured_distances.json");
            Directory.CreateDirectory(Path.GetDirectoryName(distFile));
            File.WriteAllText(distFile, JsonSerializer.Serialize(distances, new JsonSerializerOptions { WriteIndented = true }));
        }

        [Fact]
        public void RejectedOffersRemainRejectedWhenUnacceptedOrMissingTiles()
        {
            var catalog = LoadCatalog();
            var unaccepted = catalog.trips.Where(t => !t.surveyAccepted).ToList();
            Assert.Equal(8, unaccepted.Count);
            foreach (var job in unaccepted)
            {
                Assert.All(job.tiles, tile => Assert.True(HasRouteGraph(tile), tile));
                Assert.False(catalog.DeliveryAvailable(job, job.tiles[0], _ => true), $"{job.id}: unaccepted offer must not be available");
            }
        }

        [Fact]
        public void SetCurrentBacktrackPreservesRepeatedS8TileVisit()
        {
            var catalog = LoadCatalog();
            var anchors = LoadAnchors();
            foreach (var (id, secondVisitIndex, afterIndex) in new[]
            {
                ("jezewo-materialy", 19, 20), // s8-11[17] -> s8-12[18] -> s8-11[19] -> dw671-jezewo-01[20]
                ("jezewo-powrot", 6, 7),      // s8-11[4]  -> s8-12[5]  -> s8-11[6]  -> s8-10[7]
            })
            {
                var job = catalog.Find(id);
                Assert.NotNull(job);
                Assert.Equal("s8-11", job.tiles[secondVisitIndex]);
                var trip = new NavTrip(job, t => anchors.TryGetValue(t, out var a) ? (true, a.ax, a.ay) : (false, 0d, 0d), strict: true);
                for (int i = 0; i <= afterIndex; i++) trip.SetCurrent(job.tiles[i]);
                Assert.Equal(afterIndex, trip.Current);

                // Backing up across the seam into s8-11 must land on the second visit, not jump back before s8-12.
                trip.SetCurrent("s8-11");
                Assert.Equal(secondVisitIndex, trip.Current);
            }
        }

        [Fact]
        public void DefaultStartAndEmptyTrailerQualifyAllAcceptedOffers()
        {
            var catalog = LoadCatalog();
            var accepted = catalog.trips.Where(t => t.surveyAccepted).ToList();
            var eligible = new List<NavTripData>();

            foreach (var job in accepted)
            {
                // Default spawn Cargo24t must see Gross40t (jezewo-materialy) as well as Cargo24t jobs.
                string statusDefault = catalog.QualifyOffers(HasRouteGraph, true, job.tiles[0], job.pickupX, job.pickupY, "Cargo24t", eligible);
                Assert.True(eligible.Contains(job), $"{job.id} missing on Cargo24t (status={statusDefault})");

                // After unloading (Empty), player must still be able to accept any of the 5 offers.
                string statusEmpty = catalog.QualifyOffers(HasRouteGraph, true, job.tiles[0], job.pickupX, job.pickupY, "Empty", eligible);
                Assert.True(eligible.Contains(job), $"{job.id} missing on Empty (status={statusEmpty})");

                // Without a coupled trailer (null), offers must be rejected with CargoWrongRig.
                string statusSolo = catalog.QualifyOffers(HasRouteGraph, true, job.tiles[0], job.pickupX, job.pickupY, null, eligible);
                Assert.Empty(eligible);
                Assert.Equal("CargoWrongRig", statusSolo);
            }

            // A non-loadable preset (e.g. synthetic Empty offer) still rejects Cargo24t.
            Assert.False(NavTripsData.CanLoadOfferPreset("Cargo24t", "Empty"));
            Assert.True(NavTripsData.CanLoadOfferPreset("Empty", "Gross40t"));
            Assert.True(NavTripsData.CanLoadOfferPreset("Cargo24t", "Gross40t"));
        }

        [Theory]
        [InlineData("jezewo-materialy")]
        [InlineData("jezewo-powrot")]
        [InlineData("etap2-tam")]
        [InlineData("etap2-powrot")]
        public void ValidDeliveryTermsAppliesToNonDw669Offers(string id)
        {
            var eligible = new List<NavTripData>();
            void CheckRejected(Action<NavTripData> mutate, string reason)
            {
                var copy = LoadCatalog();
                var target = copy.Find(id);
                mutate(target);
                copy.QualifyOffers(HasRouteGraph, true, target.tiles[0], target.pickupX, target.pickupY, target.cargoPreset, eligible);
                Assert.DoesNotContain(target, eligible);
            }

            CheckRejected(j => j.companyId = "", "empty companyId");
            CheckRejected(j => j.agreedGrosz = 0, "zero price");
            CheckRejected(j => j.grossKg = j.maxGrossKg + 1, "overweight");
            CheckRejected(j => j.dockYawMeasured = false, "unmeasured dock yaw");
        }

        [Fact]
        public void StrictTripOffCorridorAndReentryPreservesRepeatedS8TileVisit()
        {
            var catalog = LoadCatalog();
            var anchors = LoadAnchors();
            var job = catalog.Find("jezewo-materialy");
            Assert.NotNull(job);
            var trip = new NavTrip(job, t => anchors.TryGetValue(t, out var a) ? (true, a.ax, a.ay) : (false, 0d, 0d), strict: true);
            for (int i = 0; i <= 19; i++) trip.SetCurrent(job.tiles[i]);
            Assert.Equal(19, trip.Current);
            trip.SetCurrent("off-corridor-tile");
            Assert.Equal(-1, trip.Current);
            // Returning directly to the repeated tile must keep visit 19, not jump back to 17.
            trip.SetCurrent("s8-11");
            Assert.Equal(19, trip.Current);
        }

        [Theory]
        [InlineData("etap6-tam")]
        [InlineData("etap6-powrot")]
        public void Etap6ConnectedGatesPassStrictAStarButStayUnaccepted(string id)
        {
            var job = LoadCatalog().trips.Single(t => t.id == id);
            var anchors = LoadAnchors();
            Assert.False(job.surveyAccepted);
            Assert.True(job.pickupX > 0 && job.pickupY > 0 && job.goalX > 0 && job.goalY > 0);

            var a0 = anchors[job.tiles[0]];
            var start = new Vector2((float)(job.pickupX - a0.ax), (float)(job.pickupY - a0.ay));
            var g0 = RouteGraph.Load(job.tiles[0]);
            g0.Snap(start, 500f, out _, out _, out float snapStart, truckOnly: false);
            Assert.True(snapStart <= RoutePlanner.SnapStartM, $"{id}: snapStart={snapStart:F2} m > {RoutePlanner.SnapStartM} m");

            var trip = new NavTrip(job, tile => (true, anchors[tile].ax, anchors[tile].ay), strict: true);
            Assert.False(trip.Failed, trip.FailReason);
            var limits = TruckLimits.Default;
            limits.WeightCt = 3850;
            trip.Truck = limits;
            trip.SetCurrent(job.tiles[0]);
            bool done = false;
            for (int i = 0; i < job.tiles.Length + 2 && !done; i++)
                done = trip.StepPlan(start, float.NaN);
            Assert.True(done && !trip.Failed, trip.FailReason);
            Assert.Equal(job.tiles.Length, trip.Compose(a0.ax, a0.ay));
            Assert.Equal(0, trip.RelaxedCount);
            Assert.InRange(trip.Combined.Length, 9100.0, 9250.0);
        }

        [Theory]
        [InlineData("etap3-tam")]
        [InlineData("etap3-powrot")]
        public void Etap3Dk65ContinuityPassesStrictAStarButStayUnaccepted(string id)
        {
            // Catalog still has no pickup/goal on dk65-grajewo-04 (yard unfit). Diagnostic
            // uses the measured station snap from helium-place-ofert-s25: (746526, 626442).
            const double stationX = 746526.0, stationY = 626442.0;
            var job = LoadCatalog().trips.Single(t => t.id == id);
            var anchors = LoadAnchors();
            Assert.False(job.surveyAccepted);
            if (job.pickupX <= 0 || job.pickupY <= 0) { job.pickupX = stationX; job.pickupY = stationY; }
            if (job.goalX <= 0 || job.goalY <= 0) { job.goalX = stationX; job.goalY = stationY; }
            Assert.True(job.pickupX > 0 && job.pickupY > 0 && job.goalX > 0 && job.goalY > 0);
            Assert.Equal(16, job.tiles.Length);

            var a0 = anchors[job.tiles[0]];
            var start = new Vector2((float)(job.pickupX - a0.ax), (float)(job.pickupY - a0.ay));
            var trip = new NavTrip(job, tile => (true, anchors[tile].ax, anchors[tile].ay), strict: true);
            Assert.False(trip.Failed, trip.FailReason);
            var limits = TruckLimits.Default;
            limits.WeightCt = 3850;
            trip.Truck = limits;
            trip.SetCurrent(job.tiles[0]);
            bool done = false;
            for (int i = 0; i < job.tiles.Length + 2 && !done; i++)
                done = trip.StepPlan(start, float.NaN);
            Assert.True(done && !trip.Failed, trip.FailReason);
            Assert.Equal(job.tiles.Length, trip.Compose(a0.ax, a0.ay));
            Assert.Equal(0, trip.RelaxedCount);
            _out.WriteLine($"{id}: {trip.Combined.Length:F3} m");
            Assert.InRange(trip.Combined.Length, 22000.0, 22600.0);
        }

        [Theory]
        [InlineData("etap4-tam")]
        [InlineData("etap4-powrot")]
        public void Etap4ConnectedGates04To07PassStrictAStarButStayUnaccepted(string id)
        {
            var job = LoadCatalog().trips.Single(t => t.id == id);
            var anchors = LoadAnchors();
            Assert.False(job.surveyAccepted);
            Assert.True(job.pickupX > 0 && job.pickupY > 0 && job.goalX > 0 && job.goalY > 0);
            Assert.Equal(4, job.tiles.Length);

            var a0 = anchors[job.tiles[0]];
            var start = new Vector2((float)(job.pickupX - a0.ax), (float)(job.pickupY - a0.ay));
            var trip = new NavTrip(job, tile => (true, anchors[tile].ax, anchors[tile].ay), strict: true);
            Assert.False(trip.Failed, trip.FailReason);
            var limits = TruckLimits.Default;
            limits.WeightCt = 3850;
            trip.Truck = limits;
            trip.SetCurrent(job.tiles[0]);
            bool done = false;
            for (int i = 0; i < job.tiles.Length + 2 && !done; i++)
                done = trip.StepPlan(start, float.NaN);
            Assert.True(done && !trip.Failed, trip.FailReason);
            Assert.Equal(job.tiles.Length, trip.Compose(a0.ax, a0.ay));
            Assert.Equal(0, trip.RelaxedCount);
            Assert.InRange(trip.Combined.Length, 5800.0, 5950.0);
        }
    }
}
