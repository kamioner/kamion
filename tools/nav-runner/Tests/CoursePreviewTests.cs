using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Encodings.Web;
using System.Text.Json;
using Game.Core.Navigation;
using Game.UI.Navigation;
using Game.UI.Skins;
using UnityEngine;
using Xunit;

namespace NavRunner.Tests
{
    /// <summary>
    /// Course cards show the length, time and map of the whole route. The file is made here with the planner of the game.
    /// Regenerate: KAMION_WRITE_PREVIEWS=1 dotnet test tools/nav-runner/Tests --filter CoursePreview
    /// </summary>
    public class CoursePreviewTests
    {
        const double RouteToleranceM = 10, RoadToleranceM = 25, MarginM = 1500;
        static string Nav => Path.GetFullPath(Path.Combine(Application.dataPath, "_Project", "Gameplay", "Resources", "Nav"));
        static readonly JsonSerializerOptions Json = new() { IncludeFields = true, IgnoreReadOnlyProperties = true, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

        static CoursePreview Plan(NavTripData job, Dictionary<string, (double ax, double ay)> anchors)
        {
            var trip = new NavTrip(job, id => (true, anchors[id].ax, anchors[id].ay), strict: true);
            trip.SetCurrent(job.tiles[0]);
            var limits = TruckLimits.Default;
            limits.WeightCt = (ushort)Math.Ceiling(job.grossKg / 10.0);
            trip.Truck = limits;
            var a = anchors[job.tiles[0]];
            var start = new Vector2((float)(job.pickupX - a.ax), (float)(job.pickupY - a.ay));
            for (int i = 0; i < job.tiles.Length + 2 && !trip.StepPlan(start, float.NaN); i++) { }
            Assert.True(trip.PlanDone && !trip.Failed, job.id + " " + trip.FailReason);
            Assert.Equal(job.tiles.Length, trip.Compose(a.ax, a.ay));
            var path = trip.Combined;
            var line = Enumerable.Range(0, path.Count).Select(i => (x: a.ax + path.Points[i].x, y: a.ay + path.Points[i].y)).ToList();
            double x0 = line.Min(p => p.x) - MarginM, x1 = line.Max(p => p.x) + MarginM;
            double y0 = line.Min(p => p.y) - MarginM, y1 = line.Max(p => p.y) + MarginM;
            var roads = new List<CoursePreview.Line>();
            foreach (var tile in job.tiles.Distinct())
            {
                var graph = RouteGraph.Load(tile);
                var o = anchors[tile];
                for (int e = 0; e < graph.EdgeCount; e++)
                {
                    if (graph.EdgeClass[e] < 2 || (graph.EdgeFlags[e] & RouteGraph.FlagLink) != 0 || graph.EdgeLength[e] < 40) continue;
                    var points = new List<(double x, double y)>();
                    for (int k = graph.EdgeStart[e]; k < graph.EdgeStart[e + 1]; k++)
                        points.Add((o.ax + graph.Points[k].x, o.ay + graph.Points[k].y));
                    if (points.Any(p => p.x > x0 && p.x < x1 && p.y > y0 && p.y < y1))
                        roads.Add(new CoursePreview.Line { xy = Flat(Simplify(points, RoadToleranceM)) });
                }
            }
            return new CoursePreview
            {
                id = job.id, lengthM = (int)Math.Round(path.Length), seconds = (int)Math.Round(NavEta.RemainingSeconds(path, 0f)),
                features = Features(job.id, path), route = Flat(Simplify(line, RouteToleranceM)), roads = roads.ToArray()
            };
        }

        // GPS junctions before map simplification. An unmatched route needs a new, checked description.
        static string Features(string id, RoutePath path)
        {
            var turns = Enumerable.Range(0, path.ManCount);
            var exits = turns.Where(i => path.ManType[i] == Maneuver.Roundabout).Select(i => path.ManExit[i]).ToArray();
            if (id == "przejmij-zestaw") return "Ciasny skręt w lewo · cofanie po łuku";
            return exits switch
            {
                [2] when turns.Count(i => path.ManType[i] == Maneuver.Left && path.ManTurn[i] <= -75 &&
                    path.S[path.ManPoint[i]] < 600) == 2 => "Dwa skręty w lewo · rondo, 2. zjazd",
                [1, 1] => "Dwa ronda · zawsze 1. zjazd",
                [2, 2, 2] => "Trzy ronda · zawsze 2. zjazd",
                [3, 3] => "Dwa ronda · zawsze 3. zjazd",
                [3, 2, 2, 2, 2, 2, 1] => "Wyjazd spod rampy · cofanie na wprost",
                [3, 2, 2, 2, 2, 2] => "Łuk pod wiaduktem · cofanie po łuku",
                _ => throw new InvalidDataException("Sprawdź manewry na trasie. Zjazdy: " + string.Join(", ", exits))
            };
        }

        static int[] Flat(List<(double x, double y)> points) =>
            points.SelectMany(p => new[] { (int)Math.Round(p.x), (int)Math.Round(p.y) }).ToArray();

        static List<(double x, double y)> Simplify(List<(double x, double y)> p, double tolerance)
        {
            var keep = new bool[p.Count];
            keep[0] = keep[^1] = true;
            var stack = new Stack<(int, int)>();
            stack.Push((0, p.Count - 1));
            while (stack.Count > 0)
            {
                var (i, j) = stack.Pop();
                int far = -1; double best = tolerance;
                double dx = p[j].x - p[i].x, dy = p[j].y - p[i].y, len = dx * dx + dy * dy;
                for (int k = i + 1; k < j; k++)
                {
                    double t = len > 0 ? Math.Clamp(((p[k].x - p[i].x) * dx + (p[k].y - p[i].y) * dy) / len, 0, 1) : 0;
                    double ex = p[i].x + t * dx - p[k].x, ey = p[i].y + t * dy - p[k].y, d = Math.Sqrt(ex * ex + ey * ey);
                    if (d > best) { best = d; far = k; }
                }
                if (far < 0) continue;
                keep[far] = true;
                stack.Push((i, far)); stack.Push((far, j));
            }
            return p.Where((_, i) => keep[i]).ToList();
        }

        [Fact]
        public void EveryAcceptedCourseHasACurrentPreview()
        {
            var catalog = CargoOffersValidationTests.LoadCatalog();
            var anchors = CargoOffersValidationTests.LoadAnchors();
            var career = JsonSerializer.Deserialize<CareerCatalog>(File.ReadAllText(Path.Combine(Nav, "career.authored.json")), Json);
            var jobs = catalog.trips.Where(t => t.surveyAccepted)
                .Concat(career.takeovers.Select(t => CareerCatalog.Shorten(catalog, t))).ToArray();
            var made = new CoursePreviewData { previews = jobs.Select(t => Plan(t, anchors)).ToArray() };
            string file = Path.Combine(Nav, "course_previews.json");
            if (Environment.GetEnvironmentVariable("KAMION_WRITE_PREVIEWS") == "1")
                File.WriteAllText(file, JsonSerializer.Serialize(made, Json) + "\n");
            var saved = JsonSerializer.Deserialize<CoursePreviewData>(File.ReadAllText(file), Json);
            Assert.Equal(CoursePreviewData.Schema, saved.schema);
            foreach (var expected in made.previews)
            {
                var actual = saved.Find(expected.id);
                Assert.True(actual != null, expected.id + " missing: run with KAMION_WRITE_PREVIEWS=1");
                Assert.Equal(expected.features, actual.features);
                Assert.Equal(2, actual.features.Split(" · ").Length);
                Assert.Contains(actual.features, actual.CardRoad);
                Assert.InRange(actual.lengthM, expected.lengthM - 20, expected.lengthM + 20);
                Assert.InRange(actual.seconds, expected.seconds - 10, expected.seconds + 10);
                if (actual.id == "etap2-powrot") Assert.Equal("10,1 km, ok. 33 min", actual.Text);
                if (actual.id == "przejmij-zestaw") Assert.Equal("5,3 km, ok. 15 min", actual.Text);
                var job = jobs.Single(t => t.id == expected.id);
                Assert.InRange(Math.Abs(actual.route[0] - job.pickupX) + Math.Abs(actual.route[1] - job.pickupY), 0, 80);
                Assert.InRange(Math.Abs(actual.route[^2] - job.goalX) + Math.Abs(actual.route[^1] - job.goalY), 0, 80);
            }
        }

        [Fact]
        public void RegularJobsShareTheMeasuredRouteButTakeoversDoNot()
        {
            var career = JsonSerializer.Deserialize<CareerCatalog>(File.ReadAllText(Path.Combine(Nav, "career.authored.json")), Json);
            var saved = JsonSerializer.Deserialize<CoursePreviewData>(File.ReadAllText(Path.Combine(Nav, "course_previews.json")), Json);
            var catalog = CargoOffersValidationTests.LoadCatalog();
            career.Extend(catalog);
            var anchors = CargoOffersValidationTests.LoadAnchors();
            foreach (var offer in career.regularOffers)
            {
                var preview = saved.Find(career.PreviewId(offer.id));
                Assert.NotNull(preview);
                var actual = Plan(catalog.Find(offer.id), anchors);
                Assert.Equal(actual.Text, preview.Text);
                Assert.Equal(actual.features, preview.features);
                Assert.Equal(actual.route, preview.route);
            }
            foreach (var takeover in career.takeovers) Assert.Equal(takeover.id, career.PreviewId(takeover.id));
        }

        [Fact]
        public void FirstCourseIsAnAcceptedJobWithAMeasuredStart()
        {
            using var first = JsonDocument.Parse(File.ReadAllText(Path.Combine(Nav, "first_course.authored.json")));
            var catalog = CargoOffersValidationTests.LoadCatalog();
            var career = JsonSerializer.Deserialize<CareerCatalog>(File.ReadAllText(Path.Combine(Nav, "career.authored.json")), Json);
            career.Extend(catalog);
            var job = catalog.Find(first.RootElement.GetProperty("courseId").GetString());
            Assert.NotNull(job);
            Assert.True(job.surveyAccepted && job.startX > 0 && job.AtPickup(job.tiles[0], job.startX, job.startY));
        }
    }
}
