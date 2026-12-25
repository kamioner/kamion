using System;
using System.Collections;
using System.Linq;
using Game.Controls;
using Game.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Game.Tests
{
    public class B192Wave3Tests
    {
        // Game.Tests.PlayMode has no direct reference to Unity.InputSystem.
        static Type InputType(string name) =>
            Type.GetType("UnityEngine.InputSystem." + name + ", Unity.InputSystem", true);

        static object Add(string layout) => InputType("InputSystem")
            .GetMethod("AddDevice", new[] { typeof(string), typeof(string), typeof(string) })
            .Invoke(null, new object[] { layout, null, null });

        static void Remove(object device)
        {
            if (device != null)
                InputType("InputSystem").GetMethod("RemoveDevice", new[] { InputType("InputDevice") })
                    .Invoke(null, new[] { device });
        }

        [Test]
        public void LookHasOnlyAPadRow()
        {
            var owner = new GameObject("Look");
            using var actions = new DrivingActions();
            var panel = InputBindingsPanel.Create(owner.transform, actions, InputBindingsStore.Defaults(null),
                null, null, null);
            try
            {
                const string row = "Viewport/Content/Row Rozglądanie/Binding";
                panel.PanelRect.Find("Pad").GetComponent<Button>().onClick.Invoke();
                Assert.IsNotNull(panel.PanelRect.Find(row));
                panel.PanelRect.Find("Klawiatura").GetComponent<Button>().onClick.Invoke();
                Assert.IsNotNull(panel.PanelRect.Find("Viewport/Content/Row Klakson/Binding"));
                Assert.IsNull(panel.PanelRect.Find(row), "Klawiatura nie obsługuje akcji Vector2");
            }
            finally
            {
                panel.Close();
                UnityEngine.Object.Destroy(owner);
            }
        }

        static void Queue(object device, bool pad, string button)
        {
            var type = InputType(pad ? "LowLevel.GamepadState" : "LowLevel.KeyboardState");
            var key = InputType(pad ? "LowLevel.GamepadButton" : "Key");
            object state = Activator.CreateInstance(type);
            if (button != null)
            {
                object value = Enum.Parse(key, button);
                if (pad)
                    state = type.GetMethod("WithButton").Invoke(state, new[] { value, (object)true });
                else
                {
                    var keys = Array.CreateInstance(key, 1);
                    keys.SetValue(value, 0);
                    state = Activator.CreateInstance(type, new object[] { keys });
                }
            }
            InputType("InputSystem").GetMethods().Single(m => m.Name == "QueueStateEvent" && m.IsGenericMethod)
                .MakeGenericMethod(type).Invoke(null, new[] { device, state, -1d });
        }

        [UnityTest] public IEnumerator KeyboardCancelAndRetry() => Check(false);
        [UnityTest] public IEnumerator GamepadAfterKeyboardCancelAndRetry() => Check(true);

        [TestCase(true)]
        [TestCase(false)]
        public void SwitchDeviceCancelsHiddenBinding(bool startOnPad)
        {
            var owner = new GameObject("Switch device");
            using var actions = new DrivingActions();
            actions.Enable();
            int saves = 0;
            var panel = InputBindingsPanel.Create(owner.transform, actions, InputBindingsStore.Defaults(null),
                null, () => saves++, null);
            try
            {
                void Select(bool pad) => panel.PanelRect.Find(pad ? "Pad" : "Klawiatura").GetComponent<Button>().onClick.Invoke();
                Select(startOnPad);
                panel.PanelRect.Find("Viewport/Content/Row Klakson/Binding").GetComponent<Button>().onClick.Invoke();
                var op = typeof(InputBindingsPanel).GetField("m_Op",
                    System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                Assert.IsNotNull(op.GetValue(panel));
                Select(!startOnPad);
                Assert.IsNull(op.GetValue(panel), "Operacja z poprzedniej karty nadal nasłuchuje");
                StringAssert.DoesNotContain("anuluj", panel.PanelRect.Find("Status").GetComponent<Text>().text);
                Assert.AreEqual(0, saves);
            }
            finally
            {
                panel.Close();
                UnityEngine.Object.Destroy(owner);
            }
        }

        static IEnumerator Check(bool pad)
        {
            var owner = new GameObject("B192");
            object keyboard = null, gamepad = null;
            InputBindingsPanel panel = null;
            using var actions = new DrivingActions();
            try
            {
                keyboard = Add("Keyboard");
                if (pad) gamepad = Add("Gamepad");
                object device = gamepad ?? keyboard;
                string map = pad ? DrivingActionCatalog.GamepadMap : DrivingActionCatalog.KeyboardMap;
                string cancel = pad ? "<Gamepad>/start" : "<Keyboard>/backspace";
                // Reserved controls have no default row. Seed one in memory for the comparison.
                actions.SetOverride(map, DrivingActionCatalog.CycleCamera, 0, cancel);
                actions.Enable();
                string before = actions.SaveOverrides();
                int saves = 0;
                panel = InputBindingsPanel.Create(owner.transform, actions, InputBindingsStore.Defaults(null),
                    null, () => saves++, null);
                if (pad) panel.PanelRect.Find("Pad").GetComponent<Button>().onClick.Invoke();

                Button Row(string name) => panel.PanelRect.Find("Viewport/Content/Row " + name + "/Binding")
                    .GetComponent<Button>();
                string label = Row("Zmiana kamery").GetComponentInChildren<Text>().text;
                Assert.AreEqual(pad ? "środkowy prawy przycisk" : "Backspace", label);
                var status = panel.PanelRect.Find("Status").GetComponent<Text>();
                Row("Klakson").onClick.Invoke();
                StringAssert.Contains("(" + label + " = anuluj)", status.text);

                // WORKING_VALUE: force a narrow status band in logical canvas units.
                status.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, 320f);
                var rect = status.rectTransform.rect;
                var generator = status.cachedTextGenerator;
                Assert.IsTrue(generator.Populate(status.text, status.GetGenerationSettings(rect.size)));
                Assert.Greater(generator.lineCount, 1);
                Assert.LessOrEqual(generator.rectExtents.height, rect.height * status.pixelsPerUnit + 1f);

                Queue(device, pad, pad ? "Start" : "Backspace");
                yield return null;
                Assert.AreEqual("Anulowano.", status.text);
                Assert.AreEqual(pad, InputBindingsPanel.ConsumedPadStart);
                Assert.AreEqual(0, saves);
                Assert.AreEqual(before, actions.SaveOverrides());
                Queue(device, pad, null);
                yield return null;
                Assert.IsFalse(InputBindingsPanel.ConsumedPadStart);

                Row("Klakson").onClick.Invoke();
                Queue(device, pad, pad ? "South" : "F8");
                yield return new WaitForSecondsRealtime(0.3f); // WORKING_VALUE above the 0.1 s match window
                Assert.AreEqual(1, saves);
                string path = actions.EffectivePath(map, DrivingActionCatalog.Horn, 0);
                Assert.That(path, Is.EqualTo(pad ? "<Gamepad>/buttonSouth" : "<Keyboard>/f8").IgnoreCase);
                using var expected = new DrivingActions();
                expected.SetOverride(map, DrivingActionCatalog.CycleCamera, 0, cancel);
                expected.SetOverride(map, DrivingActionCatalog.Horn, 0, path);
                Assert.AreEqual(expected.SaveOverrides(), actions.SaveOverrides());
            }
            finally
            {
                if (panel != null) panel.Close();
                Remove(gamepad);
                Remove(keyboard);
                UnityEngine.Object.Destroy(owner);
            }
        }
    }
}
