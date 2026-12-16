using System;
using System.Reflection;
using Game.Gameplay;
using Game.Vehicle.Physics;
using NUnit.Framework;

namespace Game.Tests
{
    public sealed class B914Tests
    {
        // EditMode has no direct Game.UI reference. Exercise the desktop HUD formatter and model.
        [Test]
        public void EngagedGearDuringShiftAndNeutralCancellation()
        {
            var catalog = Type.GetType("Game.UI.Skins.SkinCatalog, Game.UI", true);
            var model = Type.GetType("Game.UI.Skins.HudReadout, Game.UI", true);
            var label = Type.GetType("Game.UI.Driving.DrivingHud, Game.UI", true)
                .GetMethod("GearLabel", BindingFlags.Static | BindingFlags.NonPublic);
            var sample = typeof(ShiftFeedback).GetMethod(nameof(ShiftFeedback.Sample));
            var hud = Activator.CreateInstance(model);
            string CurrentId()
            {
                var skin = catalog.GetProperty("Current").GetValue(null);
                var info = skin.GetType().GetField("Info").GetValue(skin);
                return (string)info.GetType().GetField("id").GetValue(info);
            }

            var select = catalog.GetMethod("Select");
            var original = CurrentId();
            try
            {
                foreach (var skin in new[] { "dysp", "list" })
                {
                    select.Invoke(null, new object[] { skin, false });
                    Assert.AreEqual(skin, CurrentId());
                    foreach (bool cancel in new[] { false, true })
                    {
                        // WORKING_VALUE: synthetic drivetrain, rpm, time step and timeout.
                        var amt = new AmtController(new GearboxDefinition
                        {
                            forwardRatios = new[] { 12d, 9d, 6d, 4d }, maxLaunchGear = 3
                        }, 3);
                        amt.ForceState(3, true);
                        var engine = new Engine(new EngineDefinition
                        {
                            torqueCurveRpm = new[] { 600d, 2100d }, torqueCurveNm = new[] { 1000d, 800d },
                            dragCurveRpm = new[] { 600d, 2100d }, dragCurveNm = new[] { 10d, 20d },
                            maxRpm = 2040
                        });
                        var args = new object[] { amt, null };
                        int tick = 0;
                        void Step(int rpm = 1200, bool down = false, GearSelector selector = GearSelector.Drive)
                        {
                            Assert.Less(++tick, 500, amt.State.ToString());
                            var input = new DriverInput { Selector = selector, ManualMode = true, ShiftDown = down };
                            engine.Omega = rpm * MathUtil.RpmToRadS;
                            amt.Update(0.01, input, 10, 20, engine, 40000, 0, 0.5);
                            var message = (string)sample.Invoke(null, args);
                            var text = label.Invoke(null, new object[] { selector, amt.Manual, amt.Gear });
                            model.GetMethod("SetGear").Invoke(hud, new[] { text });
                            var shown = (string)model.GetProperty("Gear").GetValue(hud);
                            TestContext.WriteLine($"{skin} cancel={cancel} {tick} {selector} {rpm} down={down} {amt.State} gear={amt.Gear} target={amt.TargetGear} HUD={shown} {amt.LastShiftRejection}");
                            if (amt.State == AmtState.ShiftSync)
                            {
                                Assert.AreEqual(0, amt.Gear);
                                Assert.AreEqual(2, amt.TargetGear);
                            }
                            if (amt.Gear == 2) Assert.AreEqual(AmtState.ShiftEngage, amt.State);
                            // M alone means manual mode with no engaged ratio during sync.
                            Assert.AreEqual(selector == GearSelector.Neutral ? "N" :
                                amt.Gear == 0 ? "M" : "M" + amt.Gear, shown);
                            Assert.AreEqual(amt.LastShiftRejection == ShiftRejection.None, string.IsNullOrEmpty(message));
                        }

                        Step(1600);
                        Step(1600, true);
                        Assert.AreEqual(ShiftRejection.RpmTooHigh, amt.LastShiftRejection);
                        Assert.AreEqual(3, amt.Gear);
                        Step();
                        Step(down: true);
                        Assert.AreEqual(ShiftRejection.None, amt.LastShiftRejection);
                        Assert.AreEqual(2, amt.TargetGear);
                        Assert.AreEqual(3, amt.Gear);
                        while (amt.State != AmtState.ShiftSync) Step();
                        Assert.AreEqual(0, amt.Gear);
                        if (cancel)
                        {
                            Step(selector: GearSelector.Neutral);
                            Assert.AreEqual(AmtState.Idle, amt.State);
                            Assert.AreEqual(0, amt.Gear);
                        }
                        else
                        {
                            while (amt.State == AmtState.ShiftSync) Step();
                            Assert.AreEqual(AmtState.ShiftEngage, amt.State);
                            Assert.AreEqual(2, amt.Gear);
                        }
                    }
                }
            }
            finally { select.Invoke(null, new object[] { original, false }); }
        }
    }
}
