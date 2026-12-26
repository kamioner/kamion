using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.CompilerServices;
using System.Text.Json;
using Game.Controls;
using Game.Gameplay;
using Xunit;
using G = Game.Gameplay.FirstCourseGuide;
using S = Game.Gameplay.FirstCourseGuide.Step;

namespace FirstCourseRunner.Tests
{
    public class FirstCourseGuideTests
    {
        static readonly G.Controls Keys = new G.Controls { Parking = "Spacja", Throttle = "W", Brake = "S", Drive = "1", Reverse = "3" };

        static G.Observation Parked => new G.Observation { Course = true, ParkingBrake = true, Drive = true, OnRoute = true };
        static G.Observation Driving(float kmh) => new G.Observation { Course = true, Drive = true, OnRoute = true, SpeedKmh = kmh };
        static G.Observation Turn(float kmh, float metres, bool sharp = true)
        {
            var o = Driving(kmh);
            o.SlowTurn = true; o.SharpTurn = sharp; o.TurnM = metres;
            return o;
        }
        static G.Observation At(G.Dock dock, float kmh = 0f, bool reverse = false, bool parking = false) =>
            new G.Observation { Course = true, Dock = dock, SpeedKmh = kmh, Reverse = reverse, Drive = !reverse, ParkingBrake = parking };
        static G Learning(G.Learnt done) => new G(G.Status.InProgress, done);

        [Theory]
        [InlineData(true, false)]
        [InlineData(false, true)]
        public void HiddenSwingRemainsAvailableUntilShown(bool hidden, bool speaking)
        {
            var g = Learning(G.Learnt.All & ~G.Learnt.Wide);
            foreach (float metres in new[] { 180f, 45f, 20f, 5f })
            {
                var o = Turn(18f, metres);
                o.HintsHidden = hidden;
                o.VoiceBusy = speaking;
                Assert.Equal(S.None, g.Tick(o, 0.1f));
            }
            Assert.Equal(S.SwingWide, g.Tick(Turn(18f, 180f), 0.1f));
            g.Tick(Turn(18f, 20f), 0.1f);
            Assert.Equal(S.None, g.Tick(Turn(18f, 180f), 0.1f));
        }

        [Fact]
        public void RoadMessagePreemptsTheLessonButNeverTheDock()
        {
            var g = Learning(G.Learnt.Release | G.Learnt.DriveOff);
            var o = Turn(18f, 180f);
            o.RoadBusy = true;
            Assert.Equal(S.None, g.Tick(o, 0.1f));
            o.TurnM = 5f;
            Assert.Equal(S.None, g.Tick(o, 0.1f));
            Assert.Equal(S.SwingWide, g.Tick(Turn(18f, 180f), 0.1f));
            o = At(G.Dock.BackUp);
            o.RoadBusy = o.VoiceBusy = true;
            Assert.Equal(S.SelectReverse, g.Tick(o, 0.1f));
        }

        [Fact]
        public void LateBrakingDoesNotTeachAnInvisibleWideTurn()
        {
            var g = Learning(G.Learnt.Release | G.Learnt.DriveOff | G.Learnt.Gps);
            S Show(G.Observation o) => g.Tick(o, 0.1f);
            Assert.Equal(S.BrakeEarly, Show(Turn(45, 100)));
            for (int m = 99; m >= 0; m--)
            {
                var step = Show(Turn(Math.Max(20, 45 - (100 - m) * 0.33f), m));
                Assert.NotEqual(S.SwingWide, step);
            }
            Show(Driving(20));
            Assert.Equal(S.SwingWide, Show(Turn(20, 180)));
        }

        [Theory]
        [InlineData(S.SwingWide, false, false, 101, S.SwingWide)]
        [InlineData(S.SwingWide, false, false, 100, S.None)]
        [InlineData(S.BrakeEarly, false, true, 250, S.None)]
        [InlineData(S.FollowGps, false, false, 25, S.None)]
        [InlineData(S.ReleaseBrake, false, false, 25, S.ReleaseBrake)]
        [InlineData(S.SelectReverse, true, true, 0, S.SelectReverse)]
        public void One_instruction_when_a_turn_or_dock_is_near(S step, bool dock, bool speaking, float metres, S expected)
        {
            Assert.Equal(expected, G.VisibleStep(step, dock, speaking, true, metres, 20f));
        }

        [Fact]
        public void Whole_course_shows_every_hint_once_in_order()
        {
            var g = new G();
            var seen = new List<S>();
            void Run(G.Observation o, float seconds = 0.1f)
            {
                for (float t = 0; t < seconds; t += 0.1f)
                {
                    var s = g.Tick(o, 0.1f);
                    if (s != S.None && (seen.Count == 0 || seen[^1] != s)) seen.Add(s);
                }
            }
            Run(new G.Observation { OfferHere = true, ParkingBrake = true, Drive = true }, 2f);
            Run(Parked, 8f);
            Run(Driving(0f), 2f);
            Run(Driving(50f), 20f);
            for (float m = 400; m > 100; m -= 2) Run(Turn(60f, m));
            for (float m = 100; m > 0; m -= 1) Run(Turn(20f, m));
            Run(Turn(20f, 900f));
            for (float m = 60; m > 0; m -= 1) Run(Turn(20f, m));   // second turn: learnt, quiet
            Run(At(G.Dock.Setup, 8f));
            Run(At(G.Dock.BackUp, 4f));
            Run(At(G.Dock.BackUp));
            Run(At(G.Dock.BackUp, -3f, reverse: true));
            Run(At(G.Dock.Stop, -1f, reverse: true));
            Run(At(G.Dock.Park, 0f, reverse: true));
            Run(At(G.Dock.Ready, 0f, reverse: true, parking: true));
            Run(new G.Observation { Paid = true, ParkingBrake = true }, 30f);
            Assert.Equal(new[]
            {
                S.Offer, S.Welcome, S.ReleaseBrake, S.DriveOff, S.FollowGps, S.BrakeEarly, S.SwingWide, S.StopAtReverseStart,
                S.StopHere, S.SelectReverse, S.ReverseSlowly, S.StopHere, S.ParkAtDock, S.ConfirmUnload, S.Payout
            }, seen);
            Assert.Equal(G.Status.Finished, g.State);
            Assert.Equal(S.None, g.Current);
        }

        [Fact]
        public void Offer_only_where_the_course_can_be_taken_and_it_gives_up()
        {
            var g = new G();
            Assert.Equal(S.None, g.Tick(new G.Observation { ParkingBrake = true }, 0.1f));
            var here = new G.Observation { OfferHere = true };
            Assert.Equal(S.Offer, g.Tick(here, G.OfferSeconds));
            Assert.Equal(S.None, g.Tick(here, 0.1f));
            Assert.Equal(G.Status.New, g.State);
        }

        [Fact]
        public void Old_save_is_never_guided()
        {
            var g = new G();
            g.SkipIfExperienced(3);
            Assert.Equal(G.Status.NotNeeded, g.State);
            Assert.False(g.Pending);
            Assert.Equal(S.None, g.Tick(Parked, 0.1f));
            Assert.Equal(S.None, g.Tick(At(G.Dock.Ready), 0.1f));

            var fresh = new G();
            fresh.SkipIfExperienced(0);
            Assert.True(fresh.Pending);
            var running = Learning(G.Learnt.Release);   // its own first delivery is in the ledger
            running.SkipIfExperienced(1);
            Assert.Equal(G.Status.InProgress, running.State);
        }

        [Fact]
        public void Followed_hints_never_come_back()
        {
            var g = Learning(G.Learnt.All);
            Assert.Equal(S.None, g.Tick(Parked, 0.1f));
            Assert.Equal(S.None, g.Tick(Turn(70f, 150f), 0.1f));
            Assert.Equal(S.None, g.Tick(At(G.Dock.Setup, 5f), 0.1f));
            Assert.Equal(S.None, g.Tick(At(G.Dock.BackUp), 0.1f));
            Assert.Equal(S.None, g.Tick(At(G.Dock.BackUp, -3f, reverse: true), 0.1f));
            Assert.Equal(S.None, g.Tick(At(G.Dock.Stop, -1f, reverse: true), 0.1f));
            Assert.Equal(S.None, g.Tick(At(G.Dock.Park), 0.1f));
        }

        [Fact]
        public void Reversing_hint_leaves_the_player_with_the_mirrors()
        {
            var g = Learning(G.Learnt.All & ~G.Learnt.Reverse & ~G.Learnt.Backing);
            Assert.Equal(S.SelectReverse, g.Tick(At(G.Dock.BackUp), 0.1f));
            var back = At(G.Dock.BackUp, -3.6f, reverse: true);
            back.Tries = new DockTries();
            back.Tries.Tick(-7, true, false);
            Assert.Equal(S.ReverseSlowly, g.Tick(back, 0.1f));
            back.Tries.Tick(-1, false, false);
            g.Tick(back, 0.1f);
            Assert.Equal(S.None, g.Current);
            Assert.Equal(S.None, g.Tick(At(G.Dock.BackUp, 5f), 0.1f));   // pulls out for another try
        }

        [Fact]
        public void Dispatcher_speaks_first_and_gives_way_to_a_quick_player()
        {
            var g = Learning(G.Learnt.None);
            Assert.Equal(S.Welcome, g.Tick(Parked, 0.1f));
            Assert.Equal(S.DriveOff, g.Tick(Driving(0f), 0.1f));
            g = Learning(G.Learnt.None);
            g.Tick(Parked, G.WelcomeSeconds);
            Assert.Equal(S.ReleaseBrake, g.Tick(Parked, 0.1f));
        }

        [Fact]
        public void Wrong_gear_is_named_before_the_throttle()
        {
            var g = Learning(G.Learnt.None);
            var o = Driving(0f);
            o.Drive = false;
            Assert.Equal(S.SelectDrive, g.Tick(o, 0.1f));
            o.Drive = true;
            Assert.Equal(S.DriveOff, g.Tick(o, 0.1f));
        }

        [Fact]
        public void Brake_hint_stays_until_slow_and_leaves_room_to_stop()
        {
            var g = Learning(G.Learnt.Release | G.Learnt.DriveOff | G.Learnt.Gps | G.Learnt.Wide);
            float at = G.BrakeDistanceM(70f);
            Assert.InRange(at, 200f, 300f);
            Assert.Equal(S.None, g.Tick(Turn(70f, at + 20f), 0.1f));
            Assert.Equal(S.BrakeEarly, g.Tick(Turn(70f, at - 1f), 0.1f));
            Assert.Equal(S.BrakeEarly, g.Tick(Turn(35f, at - 60f), 0.1f));
            Assert.Equal(S.None, g.Tick(Turn(24f, at - 90f), 0.1f));
            Assert.True((g.Done & G.Learnt.Brake) != 0);
        }

        [Fact]
        public void Missed_brake_hint_comes_back_at_the_next_turn()
        {
            var g = Learning(G.Learnt.Release | G.Learnt.DriveOff | G.Learnt.Gps | G.Learnt.Wide);
            for (float m = 200; m > 0; m -= 5) g.Tick(Turn(60f, m), 0.1f);
            Assert.Equal(S.None, g.Tick(Turn(60f, 800f), 0.1f));
            Assert.True((g.Done & G.Learnt.Brake) == 0);
            Assert.Equal(S.BrakeEarly, g.Tick(Turn(60f, 150f), 0.1f));
        }

        [Fact]
        public void Reroute_far_from_the_turn_does_not_count_as_a_wide_turn()
        {
            var g = Learning(G.Learnt.All & ~G.Learnt.Wide);
            Assert.Equal(S.SwingWide, g.Tick(Turn(20f, 60f), 0.1f));
            Assert.Equal(S.None, g.Tick(Turn(20f, 500f), 0.1f));
            Assert.True((g.Done & G.Learnt.Wide) == 0);
            Assert.Equal(S.None, g.Tick(Turn(20f, 50f, sharp: false), 0.1f));   // roundabout: no wide swing
        }

        [Fact]
        public void GpsHintWorksWithBothRouteColours()
        {
            var text = G.Text(S.FollowGps, Keys);
            Assert.Contains("mapie", text);
            Assert.DoesNotContain("żółt", text);
        }

        [Fact]
        public void Gps_hint_waits_for_the_route()
        {
            var g = Learning(G.Learnt.Release | G.Learnt.DriveOff);
            var off = Driving(30f);
            off.OnRoute = false;
            Assert.Equal(S.None, g.Tick(off, 60f));
            Assert.Equal(S.FollowGps, g.Tick(Driving(0f), 60f));   // standing still teaches nothing
            for (int i = 0; i < 250; i++) g.Tick(Driving(30f), 0.1f);
            Assert.Equal(S.None, g.Current);
            Assert.True((g.Done & G.Learnt.Gps) != 0);
        }

        [Fact]
        public void Dock_hints_follow_the_adapter_and_leave_its_precise_messages()
        {
            var g = Learning(G.Learnt.All);
            Assert.Equal(S.None, g.Tick(At(G.Dock.Adjust), 0.1f));
            Assert.Equal(S.ConfirmUnload, g.Tick(At(G.Dock.Ready, parking: true), 0.1f));
            Assert.True(G.InDockLine(S.ReverseSlowly, G.Dock.BackUp));
            Assert.False(G.InDockLine(S.ConfirmUnload, G.Dock.Ready));
            Assert.False(G.InDockLine(S.FollowGps, G.Dock.None));
        }

        [Fact]
        public void FirstCourseAfterRestartWithAbandonedEntryStillOffersWork()
        {
            var again = G.Load(null); // Restart removes first_course.txt
            again.SkipIfExperienced(1, firstCourseRequested: true);
            Assert.True(again.Pending);
            Assert.Equal(S.Offer, again.Tick(new G.Observation { OfferHere = true }, 0.1f));
            var returning = G.Load(null);
            returning.SkipIfExperienced(1);
            Assert.False(returning.Pending);
        }

        [Fact]
        public void Abandoned_course_is_quiet_now_and_offered_again_next_time()
        {
            var g = Learning(G.Learnt.Release);
            Assert.Equal(S.None, g.Tick(new G.Observation { OfferHere = true }, 0.1f));
            Assert.Equal(G.Status.New, g.State);
            Assert.True(g.Pending);
            var again = G.Load(g.Save());
            again.SkipIfExperienced(1);   // the abandoned delivery is in the ledger
            Assert.Equal(S.Offer, again.Tick(new G.Observation { OfferHere = true }, 0.1f));
        }

        [Fact]
        public void Next_course_replaces_the_payout_line()
        {
            var g = Learning(G.Learnt.All);
            Assert.Equal(S.Payout, g.Tick(new G.Observation { Paid = true }, 0.1f));
            Assert.Equal(S.None, g.Tick(Parked, 0.1f));
            Assert.Equal(S.None, g.Tick(new G.Observation { Paid = true }, 0.1f));
        }

        [Fact]
        public void Progress_survives_a_restart_and_changes_are_reported()
        {
            var g = new G();
            int v = g.Version;
            g.Tick(Parked, 0.1f);
            Assert.NotEqual(v, g.Version);
            g.Tick(Driving(10f), 0.1f);
            v = g.Version;
            g.Tick(Driving(10f), 0.1f);
            Assert.Equal(v, g.Version);
            var back = G.Load(g.Save());
            Assert.Equal(g.State, back.State);
            Assert.Equal(g.Done, back.Done);
            Assert.NotEqual(S.ReleaseBrake, back.Tick(Parked, 0.1f));
        }

        [Theory]
        [InlineData(null, G.Status.New)]
        [InlineData("", G.Status.New)]
        [InlineData("śmieci", G.Status.New)]
        [InlineData("kamion-first-course/1;9;0", G.Status.New)]
        [InlineData("kamion-first-course/1;1", G.Status.New)]
        [InlineData("kamion-first-course/1;2;2047\r\n", G.Status.Finished)]
        [InlineData("kamion-first-course/2;x;y;z", G.Status.NotNeeded)]
        public void Damaged_or_newer_files_are_safe(string text, G.Status expected) => Assert.Equal(expected, G.Load(text).State);

        [Fact]
        public void Texts_use_the_bound_control_and_are_short()
        {
            Assert.EndsWith("Spacja", G.Text(S.ReleaseBrake, Keys));
            Assert.Contains("(S)", G.Text(S.ReleaseBrake, Keys));
            Assert.Contains("LB", G.Text(S.SelectReverse, new G.Controls { Reverse = "LB" }));
            Assert.Contains("brak przypisania", G.Text(S.DriveOff, default));
            foreach (S s in Enum.GetValues(typeof(S)))
            {
                var text = G.Text(s, Keys);
                if (s == S.None) { Assert.Null(text); continue; }
                Assert.InRange(text.Length, 5, 95);
                Assert.DoesNotContain("etap", text, StringComparison.OrdinalIgnoreCase);
            }
        }

        [Fact]
        public void Every_named_control_has_a_default_on_keyboard_and_pad()
        {
            foreach (var name in new[] { DrivingActionCatalog.ParkingBrake, DrivingActionCatalog.Throttle, DrivingActionCatalog.Brake,
                                         DrivingActionCatalog.SelectDrive, DrivingActionCatalog.SelectReverse })
            {
                var def = Array.Find(DrivingActionCatalog.All, d => d.Name == name);
                Assert.NotEmpty(def.Keyboard);
                Assert.NotEmpty(def.Gamepad);
                Assert.DoesNotContain("/", DrivingActionCatalog.GamepadControlLabel(def.Gamepad[0]));
            }
            Assert.Equal("Spacja", DrivingActionCatalog.KeyboardControlLabel("<Keyboard>/space"));
        }

        [Fact]
        public void Start_course_is_data_and_can_be_driven()
        {
            string nav = Path.Combine(Root(), "game/Assets/_Project/Gameplay/Resources/Nav");
            using var start = JsonDocument.Parse(File.ReadAllText(Path.Combine(nav, "first_course.authored.json")));
            string id = start.RootElement.GetProperty("courseId").GetString();
            using var career = JsonDocument.Parse(File.ReadAllText(Path.Combine(nav, "career.authored.json")));
            JsonElement pickup = default;
            foreach (var takeover in career.RootElement.GetProperty("takeovers").EnumerateArray())
            {
                if (takeover.GetProperty("id").GetString() != id) continue;
                Assert.True(takeover.GetProperty("enabled").GetBoolean());
                pickup = takeover;
                id = takeover.GetProperty("basedOn").GetString();
                break;
            }
            using var doc = JsonDocument.Parse(File.ReadAllText(Path.Combine(nav, "cargo_trips.authored.json")));
            foreach (var trip in doc.RootElement.GetProperty("trips").EnumerateArray())
            {
                if (trip.GetProperty("id").GetString() != id) continue;
                Assert.True(trip.GetProperty("surveyAccepted").GetBoolean());
                if (pickup.ValueKind == JsonValueKind.Undefined) pickup = trip;
                Assert.True(pickup.GetProperty("agreedGrosz").GetInt32() > 0);
                double x = pickup.GetProperty("startX").GetDouble() - pickup.GetProperty("pickupX").GetDouble();
                double y = pickup.GetProperty("startY").GetDouble() - pickup.GetProperty("pickupY").GetDouble();
                Assert.True(Math.Sqrt(x * x + y * y) <= trip.GetProperty("pickupRadiusM").GetDouble(), "start outside the pickup");
                Assert.True(trip.GetProperty("reverseX").GetDouble() > 0, "no reverse start");
                return;
            }
            Assert.Fail("course missing: " + id);
        }

        static string Root([CallerFilePath] string file = null) => Path.GetFullPath(Path.Combine(Path.GetDirectoryName(file), "../../.."));
    }
}
