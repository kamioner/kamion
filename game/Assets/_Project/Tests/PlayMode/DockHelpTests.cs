using Game.Controls;
using Game.Gameplay;
using Game.UI.Driving;
using Game.UI.Navigation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools.Constraints;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace Game.Tests
{
    /// <summary>Words, setting and drawing of the docking help. The pure logic is tested in tools/dock-runner.</summary>
    public sealed class DockHelpTests
    {
        [Test]
        public void UnloadButtonWaitsOutReboundButNeverOutlivesPermission()
        {
            float stable = 0;
            Assert.IsFalse(DeliveryDockAdapter.UnloadPrompt(true, .5f, ref stable));
            Assert.IsFalse(DeliveryDockAdapter.UnloadPrompt(false, .1f, ref stable));
            Assert.IsFalse(DeliveryDockAdapter.UnloadPrompt(true, .5f, ref stable));
            Assert.IsTrue(DeliveryDockAdapter.UnloadPrompt(true, .25f, ref stable));
            Assert.IsFalse(DeliveryDockAdapter.UnloadPrompt(false, .01f, ref stable));
        }

        [Test]
        public void ParkingHintWaitsForBothBodiesToSettle()
        {
            float stopped = 0;
            const UnloadGate.Result park = UnloadGate.Result.ParkingBrakeReleased;
            for (int i = 0; i < 6; i++)
            {
                Assert.IsFalse(DeliveryDockAdapter.ParkingPrompt(park, .3f, ref stopped));
                Assert.IsFalse(DeliveryDockAdapter.ParkingPrompt(UnloadGate.Result.Moving, .05f, ref stopped));
            }
            Assert.IsFalse(DeliveryDockAdapter.ParkingPrompt(park, .25f, ref stopped));
            Assert.IsTrue(DeliveryDockAdapter.ParkingPrompt(park, .25f, ref stopped));
            Assert.IsTrue(DeliveryDockAdapter.ParkingPrompt(UnloadGate.Result.Moving, .05f, ref stopped, true));
            Assert.IsFalse(DeliveryDockAdapter.ParkingPrompt(UnloadGate.Result.Moving, .05f, ref stopped));
            Assert.IsFalse(DeliveryDockAdapter.ParkingPrompt(UnloadGate.Result.OutsideEnvelope, .1f, ref stopped));
            Assert.IsFalse(DeliveryDockAdapter.ParkingPrompt(park, .1f, ref stopped));
        }

        [Test]
        public void HeldBrakeCannotMoveFromRetryToBack()
        {
            const System.Reflection.BindingFlags flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
            var host = new GameObject("Dock choices");
            try
            {
                var panel = host.AddComponent<DockChoicePanel>();
                var rows = new System.Collections.Generic.List<UnityEngine.UI.Selectable[]>();
                foreach (string text in new[] { "Spróbuj od nowa", "Wróć do jazdy" })
                {
                    var item = new GameObject(text, typeof(RectTransform), typeof(UnityEngine.UI.Button));
                    item.transform.SetParent(host.transform);
                    var button = item.GetComponent<UnityEngine.UI.Button>();
                    Game.UI.Layout.UiFocus.Decorate(button, () => { });
                    rows.Add(new UnityEngine.UI.Selectable[] { button });
                }
                typeof(DockChoicePanel).GetField("pendingRows", flags).SetValue(panel, rows);
                var enable = typeof(DockChoicePanel).GetMethod("EnableNavigation", flags);
                enable.Invoke(panel, new object[] { true });
                Assert.AreEqual(UnityEngine.UI.Navigation.Mode.Explicit, rows[0][0].navigation.mode);
                Assert.IsNull(rows[0][0].FindSelectableOnDown());
                enable.Invoke(panel, new object[] { false });
                Assert.AreSame(rows[1][0], rows[0][0].FindSelectableOnDown());
            }
            finally { Object.DestroyImmediate(host); }
        }

        [Test]
        public void DockLineHasNoClockBearing()
        {
            StringAssert.DoesNotContain("godz", NavText.DockHint("plac-polnoc", 12, 8, NavText.AlignTractor, true));
            StringAssert.Contains("8 m", NavText.DockHint("plac-polnoc", 12, 8, NavText.AlignTractor, true));
            // The exact distance stands at the reversing camera.
            StringAssert.DoesNotContain(" m ", NavText.DockHint("plac-polnoc", 12, 8, NavText.BackToDock));
        }

        [Test]
        public void SetupDistancesReuseBothLines()
        {
            string coach = FirstCourseGuide.Text(FirstCourseGuide.Step.StopAtReverseStart, default);
            foreach (string instruction in new[] { coach, NavText.AlignTractor })
            {
                string line = DeliveryDockAdapter.SetupHint(19, instruction);
                Assert.AreEqual(NavText.DockHint(null, 0, 19, instruction, true), line);
                Assert.AreSame(line, DeliveryDockAdapter.SetupHint(19, instruction));
                StringAssert.Contains("> 200 m", DeliveryDockAdapter.SetupHint(201, instruction));
                Assert.That(() =>
                {
                    for (int i = 40; i >= 0; i--) DeliveryDockAdapter.SetupHint(i, instruction);
                }, Is.Not.AllocatingGCMemory());
            }
        }

        [Test]
        public void ResultSaysWhatHappened()
        {
            Assert.AreEqual("Idealnie za pierwszym razem. 12 cm od osi, kąt 1°.", DockTexts.Result(-0.12, 1.2, 1, true));
            Assert.AreEqual("Naczepa w polu. 41 cm od osi, kąt 2°, próba 3.", DockTexts.Result(0.41, -2.1, 3, false));
        }

        [Test]
        public void RestoredPoseDoesNotProveAFirstTry()
        {
            var reading = DockReading.Measure(new DockEnvelope.Footprint(0, 0, 0, 4, 17),
                new DockEnvelope.Footprint(0, 0, 0, 2.55, 13.6));
            Assert.IsTrue(reading.Perfect);
            var unknown = new DockManoeuvre.Outcome(reading, 0, false);
            Assert.IsFalse(unknown.Perfect);
            Assert.AreEqual("Naczepa w polu. 0 cm od osi, kąt 0°.",
                DockTexts.Result(unknown.OffsetM, unknown.AngleDeg, unknown.Tries, unknown.Perfect));
            Assert.IsTrue(new DockManoeuvre.Outcome(reading, 1, false).Perfect);
            Assert.IsFalse(new DockManoeuvre.Outcome(reading, 1, true).Perfect);
        }

        [TestCase(-1, DockAssistLevel.Full)]
        [TestCase(0, DockAssistLevel.Off)]
        [TestCase(1, DockAssistLevel.Outline)]
        [TestCase(2, DockAssistLevel.Full)]
        [TestCase(3, DockAssistLevel.Detailed)]
        [TestCase(7, DockAssistLevel.Full)]
        public void UnknownSettingMeansFullHelp(int stored, DockAssistLevel expected) => Assert.AreEqual(expected, DockAssist.Parse(stored));

        [Test]
        public void MaterialIsInTheBuildAndPathDrawsWithoutGarbage()
        {
            var material = Resources.Load<Material>("M_DockGuide");
            Assert.IsNotNull(material);
            Assert.AreEqual("Kamion/Dock Guide", material.shader.name);
            Assert.IsTrue(material.shader.isSupported);
            var path = new ReversePath(12, 0.25);
            var paint = DockPaint.Create(path.Capacity);
            var go = new GameObject("camera");
            try
            {
                var camera = go.AddComponent<Camera>();
                camera.enabled = false;
                var at = Matrix4x4.identity;
                path.Solve(new ReversePath.Rig(3.7, 0.68, 7.63), 0.1, 0.1);
                paint.DrawPath(path, at, 2.55f, -11.8f, false, camera);
                Assert.That(() =>
                {
                    path.Solve(new ReversePath.Rig(3.7, 0.68, 7.63), 0.12, 0.1);
                    paint.DrawPath(path, at, 2.55f, -11.8f, true, camera);
                }, Is.Not.AllocatingGCMemory());
            }
            finally
            {
                Object.DestroyImmediate(go);
                paint.Dispose();
            }
        }
    }
}
