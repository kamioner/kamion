// Compose rebuilds Combined and bumps Version for the tracker. The voice must not treat that as a new route.
using System.IO;
using System.Text.RegularExpressions;
using Game.Core.Navigation;
using Game.UI.Navigation;
using UnityEngine;
using Xunit;

namespace NavRunner.Tests
{
    public class NavTripComposeVoiceTests
    {
        static (bool ok, double x, double y) Anchor(string id)
        {
            string file = Path.Combine(Application.dataPath, "..", "..", "Data", "Regions", id, "region.yaml");
            var match = Regex.Match(File.ReadAllText(file), @"origin:\s*\r?\n\s+x: ([\d.]+)\s*\r?\n\s+y: ([\d.]+)");
            return (match.Success, double.Parse(match.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture),
                double.Parse(match.Groups[2].Value, System.Globalization.CultureInfo.InvariantCulture));
        }

        [Fact]
        public void Compose_DoesNotRepeatTheSameAnnouncement()
        {
            string tripsFile = Path.Combine(Application.dataPath, "_Project", "Gameplay", "Resources", "Nav", "nav_trips.json");
            var data = JsonUtility.FromJson<NavTripsData>(File.ReadAllText(tripsFile)).Find("tykocin");
            Assert.NotNull(data);
            var trip = new NavTrip(data, Anchor);
            trip.SetCurrent("bialystok-industrial-c");
            var start = new Vector2(729.5f, -395.7f);
            while (!trip.StepPlan(start, -152f)) { }
            Assert.False(trip.Failed, trip.FailReason);
            var origin = Anchor("bialystok-industrial-c");
            trip.Compose(origin.x, origin.y);
            var c = trip.Combined;
            Assert.True(c.ManCount > 0);

            var tracker = new RouteTracker();
            var driver = new NavVoiceDriver();
            var queue = new NavVoiceQueue();
            var guide = new NavGuidance();
            float speed = 50f / 3.6f;
            int announceAt = -1;
            for (int i = 0; i < c.Count; i++)
            {
                Vector2 pos = c.Points[i];
                Vector2 d = c.Points[System.Math.Min(i + 1, c.Count - 1)] - pos;
                float heading = d.sqrMagnitude > 1e-6f ? Mathf.Atan2(d.x, d.y) * Mathf.Rad2Deg : 0f;
                tracker.Update(c, pos, heading, speed, 0.1f, ref guide);
                int qn = driver.Update(trip.NamesGraph, c, ref guide, speed, queue);
                if (qn > 0)
                {
                    announceAt = i;
                    while (queue.TryDequeue(out _)) { }
                    break;
                }
            }
            Assert.True(announceAt >= 0, "trip should announce at least one manoeuvre");
            int planVer = c.PlanVersion;
            int ver = c.Version;

            trip.Compose(origin.x, origin.y);
            Assert.True(ReferenceEquals(c, trip.Combined));
            Assert.True(trip.Combined.Version > ver);
            Assert.Equal(planVer, trip.Combined.PlanVersion);

            int i2 = announceAt;
            Vector2 pos2 = trip.Combined.Points[i2];
            Vector2 d2 = trip.Combined.Points[System.Math.Min(i2 + 1, trip.Combined.Count - 1)] - pos2;
            float heading2 = d2.sqrMagnitude > 1e-6f ? Mathf.Atan2(d2.x, d2.y) * Mathf.Rad2Deg : 0f;
            tracker.Update(trip.Combined, pos2, heading2, speed, 0.1f, ref guide);
            int again = driver.Update(trip.NamesGraph, trip.Combined, ref guide, speed, queue);
            Assert.Equal(0, again);
        }

        [Fact]
        public void ReplanCurrentLeg_Compose_AllowsTheAnnouncementAgain()
        {
            string tripsFile = Path.Combine(Application.dataPath, "_Project", "Gameplay", "Resources", "Nav", "nav_trips.json");
            var data = JsonUtility.FromJson<NavTripsData>(File.ReadAllText(tripsFile)).Find("tykocin");
            var trip = new NavTrip(data, Anchor);
            trip.SetCurrent("bialystok-industrial-c");
            var start = new Vector2(729.5f, -395.7f);
            while (!trip.StepPlan(start, -152f)) { }
            Assert.False(trip.Failed, trip.FailReason);
            var origin = Anchor("bialystok-industrial-c");
            trip.Compose(origin.x, origin.y);
            var c = trip.Combined;

            var tracker = new RouteTracker();
            var driver = new NavVoiceDriver();
            var queue = new NavVoiceQueue();
            var guide = new NavGuidance();
            float speed = 50f / 3.6f;
            int announceAt = -1;
            for (int i = 0; i < c.Count; i++)
            {
                Vector2 pos = c.Points[i];
                Vector2 d = c.Points[System.Math.Min(i + 1, c.Count - 1)] - pos;
                float heading = d.sqrMagnitude > 1e-6f ? Mathf.Atan2(d.x, d.y) * Mathf.Rad2Deg : 0f;
                tracker.Update(c, pos, heading, speed, 0.1f, ref guide);
                if (driver.Update(trip.NamesGraph, c, ref guide, speed, queue) > 0)
                {
                    announceAt = i;
                    while (queue.TryDequeue(out _)) { }
                    break;
                }
            }
            Assert.True(announceAt >= 0);

            Vector2 here = c.Points[announceAt];
            Vector2 dir = c.Points[System.Math.Min(announceAt + 1, c.Count - 1)] - here;
            float hdg = dir.sqrMagnitude > 1e-6f ? Mathf.Atan2(dir.x, dir.y) * Mathf.Rad2Deg : 0f;
            Assert.True(trip.PlanLeg(trip.Current, here, hdg));
            int planVer = c.PlanVersion;
            trip.Compose(origin.x, origin.y);
            Assert.True(trip.Combined.PlanVersion > planVer);

            tracker.Reset();
            tracker.Update(trip.Combined, trip.Combined.Points[0], hdg, speed, 0.1f, ref guide);
            // Drive until the voice would speak; a new plan must be allowed to announce.
            int spoken = 0;
            for (int i = 0; i < trip.Combined.Count && spoken == 0; i++)
            {
                Vector2 pos = trip.Combined.Points[i];
                Vector2 d = trip.Combined.Points[System.Math.Min(i + 1, trip.Combined.Count - 1)] - pos;
                float heading = d.sqrMagnitude > 1e-6f ? Mathf.Atan2(d.x, d.y) * Mathf.Rad2Deg : 0f;
                tracker.Update(trip.Combined, pos, heading, speed, 0.1f, ref guide);
                spoken += driver.Update(trip.NamesGraph, trip.Combined, ref guide, speed, queue);
                while (queue.TryDequeue(out _)) { }
            }
            Assert.True(spoken > 0, "re-planned current leg must be allowed to announce again");
        }

        [Fact]
        public void Compose_CopiesManInForCurrentLeg()
        {
            string tripsFile = Path.Combine(Application.dataPath, "_Project", "Gameplay", "Resources", "Nav", "nav_trips.json");
            var data = JsonUtility.FromJson<NavTripsData>(File.ReadAllText(tripsFile)).Find("tykocin");
            var trip = new NavTrip(data, Anchor);
            trip.SetCurrent("bialystok-industrial-c");
            var start = new Vector2(729.5f, -395.7f);
            while (!trip.StepPlan(start, -152f)) { }
            Assert.False(trip.Failed, trip.FailReason);
            var origin = Anchor("bialystok-industrial-c");
            trip.Compose(origin.x, origin.y);

            var c = trip.Combined;
            var leg = trip.Legs[trip.Current];
            int copied = 0, laterNeg = 0, laterAny = 0;
            int m = 0;
            for (int i = trip.Current; i < trip.Legs.Length; i++)
            {
                var p = trip.Legs[i].Path;
                bool last = i == trip.Legs.Length - 1;
                for (int k = 0; k < p.ManCount; k++)
                {
                    if (p.ManType[k] == Maneuver.Arrive && !last) continue;
                    Assert.True(m < c.ManCount);
                    if (i == trip.Current)
                    {
                        Assert.Equal(p.ManIn[k], c.ManIn[m]);
                        if (c.ManIn[m] >= 0) copied++;
                    }
                    else
                    {
                        laterAny++;
                        Assert.True(c.ManIn[m] < 0, "later-tile manoeuvre must not point at a foreign graph edge");
                        if (c.ManIn[m] < 0) laterNeg++;
                    }
                    m++;
                }
            }
            Assert.True(copied > 0, "current leg of tykocin should keep at least one incoming edge for the lane bar");
            Assert.True(laterAny > 0 && laterNeg == laterAny);
            Assert.True(leg.Path.ManCount > 0);
        }
    }
}
