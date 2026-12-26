using System;
using Game.Controls;
using Game.Core;
using Game.UI.Driving;
using Game.UI.Layout;
using Game.UI.Navigation;
using Game.Vehicle.Runtime;
using Game.World;
using Game.World.Streaming;
using UnityEngine;
using UnityEngine.InputSystem;
using Footprint = Game.Gameplay.DockEnvelope.Footprint;
using Cue = Game.Gameplay.ReverseCoach.Cue;
using GearSelector = Game.Vehicle.Physics.GearSelector;

namespace Game.Gameplay
{
    /// <summary>
    /// The docking manoeuvre as the player lives it: the place painted on the ground, the predicted trailer path and readings
    /// at the reversing camera, the remembered place to return to, "Spróbuj od nowa", "Oddaj placowemu" and the moment the
    /// trailer stands in the dock. What counts as docked, and the payment, stay in <see cref="DeliveryDockAdapter"/>.
    /// The physics is only read. A return uses the same placement as every spawn. No allocation while driving.
    /// </summary>
    [DefaultExecutionOrder(60)]   // after DeliveryDockAdapter.LateUpdate
    public sealed class DockManoeuvre : MonoBehaviour
    {
        // WORKING_VALUE
        const double PathM = 12, StepM = 0.25;
        const float StandingMs = 0.05f, HoldS = 0.7f, StuckS = 4f, NoteS = 5f, FlashS = 2.5f, SecondLookM = 25f;

        /// <summary>How the trailer got into the dock. No effect on the agreed payment.</summary>
        public readonly struct Outcome
        {
            public readonly double OffsetM, AngleDeg;
            public readonly int Tries;
            public readonly bool Perfect, HandedOver;
            public Outcome(in DockReading r, int tries, bool handedOver)
            {
                OffsetM = r.RearOffsetM;
                AngleDeg = r.AngleDeg;
                Tries = tries;
                HandedOver = handedOver;
                Perfect = tries > 0 && r.Perfect && !handedOver;
            }
        }

        /// <summary>Position on the map in metres (east, height, north) and rotation of both bodies.</summary>
        struct SavedPose
        {
            public bool Valid;
            public double Ax, Ay, Az, Bx, By, Bz;
            public Quaternion A, B;
        }

        DrivingLabBootstrap lab;
        DeliveryDockAdapter dock;
        NavStreamFollower navigation;
        PcInputBridge input;
        DockPaint paint;
        DockHelpView view;
        readonly ReversePath path = new ReversePath(PathM, StepM);
        readonly ReverseCoach coach = new ReverseCoach();
        readonly DockTries tries = new DockTries();
        readonly Transform[] own = new Transform[2];

        DeliveryFlow delivery;
        object trailerModel;
        SavedPose saved;
        ReversePath.Rig rig;
        ReversingCamera reversing;
        Camera reversingCamera;
        double centreAhead;
        float rear, width;

        NavTripData course;
        Footprint place;
        double anchorX, anchorY, anchorZ;
        int looks;
        bool active, wasParked, holdUsed, prompted, promptHandOver;
        int soundedTry;
        float held, stuck, flash, noteUntil;
        string note, prompt, result;

        /// <summary>Tries of the current delivery.</summary>
        public DockTries Tries => active ? tries : null;
        public string ResultFor(Guid id) => delivery?.DeliveryId == id && Last.HasValue ? result : null;
        /// <summary>Set when the trailer stands in the dock, null before that. For the summary of the course.</summary>
        public Outcome? Last { get; private set; }

        internal static void Install(DrivingLabBootstrap bootstrap, NavStreamFollower follower)
        {
            if (bootstrap.TryGetComponent<DockManoeuvre>(out _)) return;
            var added = bootstrap.gameObject.AddComponent<DockManoeuvre>();
            added.lab = bootstrap;
            added.navigation = follower;
        }

        void OnDisable()
        {
            dock = null;   // its view may already be gone when the scene unloads
            End();
        }
        void OnDestroy() => paint?.Dispose();

        // ------------------------------------------------------------------ frame

        void LateUpdate()
        {
            if (Game.UI.Skins.MainMenu.MainMenuScreen.Paused) return;
            if (dock == null && !TryGetComponent(out dock)) return;
            var truck = lab.vehicle;
            var ws = WorldStreamer.Active;
            Footprint box = default;
            if (truck == null || !truck.Initialized || !truck.Coupled || ws == null ||
                !dock.TryManoeuvre(out place, out box, out course))
            {
                End();
                return;
            }
            var trailer = truck.Trailer;
            if (!Prepare(truck, trailer)) return;
            active = true;
            var flow = navigation.Offers?.Active;
            if (!ReferenceEquals(flow, delivery)) Begin(flow);

            float speed = (float)truck.Model.SpeedForward;
            if (Mathf.Abs(speed) < StandingMs) speed = 0f;
            bool parked = dock.CanUnload;
            var reading = DockReading.Measure(place, box);
            if (tries.Tick(speed * Time.deltaTime, AtStart(truck, ws), parked)) Remember(truck, trailer, ws);
            // Loaded in the middle of the manoeuvre, or the starting place was skipped: use the surveyed one.
            if (!tries.Frozen && tries.Trying && course.reverseX > 0 && course.reverseY > 0)
            {
                saved.Valid = false;
                tries.UseGivenPlace();
            }

            Settle(parked, reading);
            var level = DockAssist.Level;
            Paint(level, ws, trailer, reading.Now == DockReading.State.InPlace);
            Message(level, parked, speed, reading.Now == DockReading.State.InPlace);
            Guide(truck, trailer, box, reading, speed, level);
            view.Place();
            dock.LowerView(view.BottomFraction());
            Hold(parked, speed);
        }

        void Begin(DeliveryFlow flow)
        {
            delivery = flow;
            coach.Reset();
            tries.Reset();
            saved = default;
            Last = null;
            result = note = null;
            wasParked = false;
            soundedTry = 0;
            stuck = flash = 0f;
            looks = 0;
        }

        void End()
        {
            if (!active) return;
            active = prompted = false;
            coach.Reset();
            looks = 0;
            held = 0f;
            paint?.Show(false, false);
            view?.Hide();
            if (dock != null)
            {
                dock.SetRetryPrompt(false);
                dock.LowerView(0f);
            }
        }

        bool Prepare(VehicleBody truck, TrailerBody trailer)
        {
            if (view == null)
            {
                var hud = GetComponentInChildren<DrivingHud>(true);
                if (hud == null) return false;
                view = new DockHelpView(hud, OpenChoice);
                paint = DockPaint.Create(path.Capacity);
            }
            if (ReferenceEquals(trailerModel, trailer.Model)) return true;
            trailerModel = trailer.Model;
            own[0] = truck.transform;
            own[1] = trailer.transform;
            var def = truck.Model.Def;
            double axle = 0;
            foreach (var a in trailer.Model.Def.axles) axle -= a.positionZ;
            rig = new ReversePath.Rig(def.axles[0].positionZ - def.axles[1].positionZ,
                def.fifthWheel.position.z - def.axles[1].positionZ, axle / trailer.Model.Def.axles.Length);
            double left = double.PositiveInfinity, right = -left, back = left, front = -left;
            foreach (var part in trailer.Model.Def.bodyBoxes)
            {
                left = Math.Min(left, part.center.x - part.size.x / 2);
                right = Math.Max(right, part.center.x + part.size.x / 2);
                back = Math.Min(back, part.center.z - part.size.z / 2);
                front = Math.Max(front, part.center.z + part.size.z / 2);
            }
            centreAhead = (back + front) / 2;
            rear = (float)back;
            width = (float)(right - left);
            reversing = trailer.GetComponentInChildren<ReversingCamera>(true);
            reversingCamera = reversing != null ? reversing.GetComponent<Camera>() : null;
            return true;
        }

        // ------------------------------------------------------------------ picture

        void Paint(DockAssistLevel level, WorldStreamer ws, TrailerBody trailer, bool good)
        {
            if (paint == null) return;
            bool on = level != DockAssistLevel.Off;
            var nav = navigation.nav;
            bool start = on && nav != null && nav.ReverseStart.HasValue;
            if (on)
            {
                var body = trailer.Body.position;
                bool near = Math.Abs(place.X - ws.AnchorX - body.x) + Math.Abs(place.Z - ws.AnchorY - body.z) < SecondLookM;
                // Again close up (more of the ground is loaded) and after the scene origin moved.
                if (looks == 0 || (looks == 1 && near) || anchorX != ws.AnchorX || anchorY != ws.AnchorY || anchorZ != ws.AnchorZ)
                {
                    looks = near ? 2 : 1;
                    anchorX = ws.AnchorX;
                    anchorY = ws.AnchorY;
                    anchorZ = ws.AnchorZ;
                    paint.BuildPlace(Local(ws, place.X, place.Z, body.y), Yaw(place.Yaw), (float)place.Width, (float)place.Length, own);
                    if (course.reverseX > 0 && course.reverseY > 0)
                        paint.BuildStart(Local(ws, course.reverseX, course.reverseY, body.y),
                            Quaternion.Euler(0f, course.reverseHeadingDeg, 0f), own);
                }
                flash = Mathf.Max(0f, flash - Time.deltaTime / FlashS);
                paint.SetColor(good, flash);
            }
            paint.Show(on, start);
        }

        void Guide(VehicleBody truck, TrailerBody trailer, in Footprint box, in DockReading reading,
            float speed, DockAssistLevel level)
        {
            bool full = level == DockAssistLevel.Full || level == DockAssistLevel.Detailed;
            bool camera = full && reversing != null && reversing.Active;
            bool reverse = truck.Input.Selector == GearSelector.Reverse;
            bool inPlace = reading.Now == DockReading.State.InPlace;
            bool advising = full && (reverse || coach.Pulling) && !truck.Input.ParkingBrake &&
                !inPlace && !dock.CanUnload && dock.Phase != FirstCourseGuide.Dock.None;
            Cue cue = Cue.None;
            if (camera || advising)
            {
                // Use both physics poses from the same step as DeliveryDockAdapter.Observe.
                var forward = truck.Body.rotation * Vector3.forward;
                double bend = Math.IEEERemainder(Math.Atan2(forward.x, forward.z) - box.Yaw, 2 * Math.PI);
                double wheel = truck.Model.Steering.Angle;
                if (camera) DrawPath(trailer, box, inPlace, wheel, bend);
                if (advising) cue = coach.Tick(rig, centreAhead, place, box, bend, wheel, speed, reverse,
                    Time.deltaTime, truck.Input.Throttle > 0.2 && truck.Input.Brake < 0.05);
            }
            if (!advising) coach.Reset();
            if (camera && level == DockAssistLevel.Detailed && reading.Now == DockReading.State.Approach)
                view.ShowReading(reading.ToGoM, reading.RearOffsetM, reading.AngleDeg);
            else view.HideReading();

            // Same slot as the retry prompt. The normal dock line takes over for the
            // brake and unloading. Never fall back to a canned steering tip on a miss.
            bool covered = prompted || note != null;
            view.ShowInstruction(covered ? null : Instruction(cue), cue == Cue.Entering);
            dock.SetRetryPrompt(prompted || advising);
        }

        static string Instruction(Cue cue) => cue switch
        {
            Cue.Left => "Skręć w lewo",
            Cue.Right => "Skręć w prawo",
            Cue.Straight => "Cofaj prosto",
            Cue.Straighten => "Dobrze, prostuj",
            Cue.Entering => "Tył w polu, cofaj prosto",
            Cue.Unfold => "Za mocno się łamie, podjedź do przodu",
            Cue.PullAhead => "Podjedź prosto do przodu",
            Cue.Resume => "Teraz włącz wsteczny",
            Cue.Check => "Stój. Sprawdź przejazd.",
            _ => null
        };

        void DrawPath(TrailerBody trailer, in Footprint box, bool inPlace, double wheel, double bend)
        {
            if (paint == null || reversingCamera == null) return;
            path.Solve(rig, wheel, bend);
            bool good = inPlace || path.FirstFit(place, box, centreAhead) >= 0;
            paint.DrawPath(path, trailer.transform.localToWorldMatrix, width, rear, good, reversingCamera);
        }

        /// <summary>The trailer stands in the dock with the brake on: sound, flash and the result, once per try.</summary>
        void Settle(bool parked, in DockReading reading)
        {
            if (parked && !wasParked)
            {
                // The checkpoint contains poses only. Zero means the previous attempts are unknown.
                bool complete = delivery != null && navigation.AcceptedId == delivery.DeliveryId;
                Last = new Outcome(reading, complete ? tries.Current : 0, tries.HandedOver);
                var outcome = Last.Value;
                if (outcome.HandedOver) result = DockTexts.PlacedResult;
                else if (DockAssist.Level == DockAssistLevel.Detailed)
                    result = DockTexts.Result(outcome.OffsetM, outcome.AngleDeg, outcome.Tries, outcome.Perfect);
                else result = !outcome.Perfect ? "Naczepa w polu."
                    : outcome.Tries == 1 ? "Idealnie za pierwszym razem." : "Idealnie w polu.";
                if (soundedTry != tries.Current)
                {
                    soundedTry = tries.Current;
                    flash = 1f;
                    AudioCues.Request(AudioCue.DockBump);
                }
            }
            else if (!parked && wasParked)
            {
                Last = null;
                result = null;
            }
            wasParked = parked;
        }

        void Message(DockAssistLevel level, bool parked, float speed, bool inPlace)
        {
            bool wasPrompted = prompted;
            prompted = false;
            stuck = tries.Trying && speed == 0f && !inPlace ? stuck + Time.deltaTime : 0f;
            if (result != null) { view.ShowMessage(level == DockAssistLevel.Off ? null : result, true); return; }
            if (note != null && speed == 0f && Time.unscaledTime < noteUntil) { view.ShowMessage(note, false); return; }
            note = null;
            bool show = level != DockAssistLevel.Off && !parked && speed == 0f && tries.CanRetry && !inPlace &&
                (tries.CanHandOver || (tries.Trying && (tries.Failed > 0 || stuck >= StuckS)));
            if (show && (!wasPrompted || promptHandOver != tries.CanHandOver))
                prompt = DockTexts.Prompt(Keys(), promptHandOver = tries.CanHandOver);
            prompted = show;
            view.ShowMessage(show ? prompt : null, false);
        }

        void Note(string text)
        {
            note = text;
            noteUntil = Time.unscaledTime + NoteS;
        }

        // ------------------------------------------------------------------ the way out

        // Neutral has no reason to be held, so holding it opens the choice on the keyboard and on the pad,
        // also after rebinding. Nothing happens before the player confirms in the panel.
        void Hold(bool parked, float speed)
        {
            if (input == null) TryGetComponent(out input);
            bool pressed = input != null && input.Actions != null && !UiFocus.HasModal &&
                (input.Actions.Keyboard.SelectNeutral.IsPressed() || input.Actions.Gamepad.SelectNeutral.IsPressed());
            if (!pressed) { held = 0f; holdUsed = false; return; }
            if (holdUsed || parked || !tries.CanRetry) return;
            held += Time.unscaledDeltaTime;
            if (held < HoldS) return;
            holdUsed = true;
            OpenChoice();
        }

        void OpenChoice()
        {
            if (!active || dock.CanUnload || !tries.CanRetry) return;
            if (Mathf.Abs((float)lab.vehicle.Model.SpeedForward) > 0.3f) { Note(DockTexts.Stop); return; }
            DockChoicePanel.Open(() => TryAgain(), tries.CanHandOver ? () => HandOver() : (Action)null);
        }

        string Keys()
        {
            if (input == null || input.Actions == null) return null;
            string key = Path(input.Actions.Keyboard.SelectNeutral), pad = Gamepad.current != null ? Path(input.Actions.Gamepad.SelectNeutral) : null;
            if (key != null) key = DrivingActionCatalog.KeyboardControlLabel(key) ?? input.Actions.Keyboard.SelectNeutral.GetBindingDisplayString();
            if (pad != null) pad = DrivingActionCatalog.GamepadControlLabel(pad);
            return key == null ? pad : pad == null ? key : key + " lub " + pad;
        }

        static string Path(InputAction action)
        {
            foreach (var b in action.bindings)
                if (!b.isComposite && !string.IsNullOrEmpty(b.effectivePath)) return b.effectivePath;
            return null;
        }

        /// <summary>"Spróbuj od nowa": the combination stands where the manoeuvre began. The delivery goes on.</summary>
        public bool TryAgain()
        {
            if (!active || !tries.CanRetry) return false;
            if (!PlaceAtReverseStart()) { Note(DockTexts.Taken); return false; }
            dock.ReturnedToStart();
            coach.Reset();
            tries.Returned();
            result = null;
            Note(DockTexts.Returned);
            return true;
        }

        /// <summary>"Oddaj placowemu": the trailer stands in the dock. The player still confirms the unloading.</summary>
        public bool HandOver()
        {
            if (!active || !tries.CanHandOver) return false;
            if (!PlaceInDock()) { Note(DockTexts.Taken); return false; }
            tries.GivenAway();
            return true;
        }

        /// <summary>Puts the stopped combination at the remembered (or surveyed) start. False when the place is taken.</summary>
        bool PlaceAtReverseStart()
        {
            var ws = WorldStreamer.Active;
            if (!active || ws == null) return false;
            var truck = lab.vehicle;
            if (!saved.Valid)
            {
                if (!(course.reverseX > 0 && course.reverseY > 0)) return false;
                return Place(Local(ws, course.reverseX, course.reverseY, truck.Body.position.y),
                    Quaternion.Euler(0f, course.reverseHeadingDeg, 0f));
            }
            Vector3 a = Local(ws, saved.Ax, saved.Az, (float)(saved.Ay - ws.AnchorZ));
            Vector3 b = Local(ws, saved.Bx, saved.Bz, (float)(saved.By - ws.AnchorZ));
            const float length = StartClearance.FrontM + 1.2f;
            if (!DockPaint.Free(a + saved.A * Vector3.forward * (StartClearance.FrontM - length / 2f), saved.A, 2.5f, length, own) ||
                !DockPaint.Free(b + saved.B * Vector3.forward * (float)centreAhead, saved.B, width, 2f * ((float)centreAhead - rear), own))
                return false;
            var flat = Vector3.ProjectOnPlane(saved.A * Vector3.forward, Vector3.up);
            lab.RecoverTo(a, Quaternion.LookRotation(flat, Vector3.up), DockTexts.Returned);
            // The spawn stands the trailer straight behind the cab. Bring back the remembered angle.
            truck.SetPose(a, saved.A);
            truck.Trailer.SetPose(b, saved.B);
            Physics.SyncTransforms();
            return true;
        }

        /// <summary>Puts the stopped combination into the dock, trailer in the middle of the place, cab straight ahead.</summary>
        bool PlaceInDock()
        {
            var ws = WorldStreamer.Active;
            if (!active || ws == null) return false;
            var yaw = Yaw(place.Yaw);
            float ahead = -(float)centreAhead - (float)lab.vehicle.Model.Def.fifthWheel.position.z;
            return Place(Local(ws, place.X, place.Z, lab.vehicle.Body.position.y) + yaw * Vector3.forward * ahead, yaw);
        }

        bool Place(Vector3 tractor, Quaternion heading)
        {
            tractor.y = DockPaint.Ground(tractor, own);
            var middle = tractor + heading * Vector3.forward * ((StartClearance.FrontM - StartClearance.RearM) / 2f);
            if (!DockPaint.Free(middle, heading, 2f * StartClearance.HalfWidthM, StartClearance.FrontM + StartClearance.RearM, own)) return false;
            lab.RecoverTo(tractor, heading, "");
            return true;
        }

        // ------------------------------------------------------------------ positions

        bool AtStart(VehicleBody truck, WorldStreamer ws)
        {
            if (!(course.reverseX > 0 && course.reverseY > 0)) return true;
            var p = truck.Body.position;
            var f = truck.Body.rotation * Vector3.forward;
            return DeliveryDockAdapter.AtReverseStart(
                new Vector2((float)(course.reverseX - ws.AnchorX - p.x), (float)(course.reverseY - ws.AnchorY - p.z)),
                Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg, course.reverseHeadingDeg);
        }

        void Remember(VehicleBody truck, TrailerBody trailer, WorldStreamer ws)
        {
            Vector3 a = truck.Body.position, b = trailer.Body.position;
            saved = new SavedPose
            {
                Valid = true, A = truck.Body.rotation, B = trailer.Body.rotation,
                Ax = ws.AnchorX + a.x, Ay = ws.AnchorZ + a.y, Az = ws.AnchorY + a.z,
                Bx = ws.AnchorX + b.x, By = ws.AnchorZ + b.y, Bz = ws.AnchorY + b.z
            };
        }

        static Vector3 Local(WorldStreamer ws, double east, double north, float y) =>
            new Vector3((float)(east - ws.AnchorX), y, (float)(north - ws.AnchorY));

        static Quaternion Yaw(double radians) => Quaternion.Euler(0f, (float)(radians * 180 / Math.PI), 0f);
    }
}
