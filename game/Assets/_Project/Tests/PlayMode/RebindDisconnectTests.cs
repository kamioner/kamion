using System;
using System.Linq;
using System.Reflection;
using Game.Controls;
using Game.UI;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests
{
    // PlayMode has no direct assembly reference to Unity.InputSystem.
    public sealed class RebindDisconnectTests
    {
        static readonly Type SystemApi = Type.GetType("UnityEngine.InputSystem.InputSystem, Unity.InputSystem", true);
        const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
        DrivingActions actions;
        InputBindingsPanel panel;
        object first, second;
        int saves;

        [TestCase("<Keyboard>/n")]
        [TestCase("<Keyboard>/enter")]
        [TestCase("<Keyboard>/numpadEnter")]
        public void DrivingBindingTakesPrecedenceOverNavigationShortcut(string key)
        {
            using var input = new DrivingActions();
            Assert.IsFalse(input.UsesKey(key));
            input.SetOverride(DrivingActionCatalog.KeyboardMap, DrivingActionCatalog.Horn, 0, key);
            Assert.IsTrue(input.UsesKey(key));
            input.ResetToDefaults();
            Assert.IsFalse(input.UsesKey(key));
        }

        static object AddPad() => SystemApi.GetMethods().Single(m => m.Name == "AddDevice" &&
            !m.IsGenericMethod && m.GetParameters()[0].ParameterType == typeof(string))
            .Invoke(null, new object[] { "Gamepad", null, null });

        static void Remove(ref object pad)
        {
            if (pad == null) return;
            SystemApi.GetMethod("RemoveDevice").Invoke(null, new[] { pad });
            pad = null;
        }

        static object Field(object target, string name) => target.GetType().GetField(name).GetValue(target);
        object Operation => typeof(InputBindingsPanel).GetField("m_Op", Private).GetValue(panel);
        static bool Enabled(DrivingActionSet set)
        {
            var map = Field(set, "Map");
            return (bool)map.GetType().GetProperty("enabled").GetValue(map);
        }

        void Open(bool pad)
        {
            panel = new GameObject("Rebind test").AddComponent<InputBindingsPanel>();
            void Set(string name, object value) => typeof(InputBindingsPanel).GetField(name, Private).SetValue(panel, value);
            Set("m_Actions", actions);
            Set("m_Save", (Action)(() => saves++));
            Set("m_GamepadPage", pad);
            typeof(InputBindingsPanel).GetMethod("BeginRebind", Private).Invoke(panel,
                new[] { Field(pad ? actions.Gamepad : actions.Keyboard, "SelectDrive"), (object)0 });
            Assert.That(Operation, Is.Not.Null);
            Assert.That(Enabled(pad ? actions.Gamepad : actions.Keyboard), Is.False);
        }

        [SetUp]
        public void Setup()
        {
            saves = 0;
            actions = new DrivingActions();
            actions.SetOverride(DrivingActionCatalog.GamepadMap, DrivingActionCatalog.SelectDrive, 0, "<Gamepad>/buttonNorth");
            actions.Enable();
            first = AddPad();
        }

        [TearDown]
        public void Cleanup()
        {
            if (panel) panel.Close();
            Remove(ref first);
            Remove(ref second);
            actions.Dispose();
        }

        [Test]
        public void LastPad_CancelsOnce_RestoresMap()
        {
            int calls = 0;
            bool changed = true;
            Action<bool> done = value => { calls++; changed = value; };
            var op = typeof(DrivingActions).GetMethod("StartRebind").Invoke(actions,
                new object[] { Field(actions.Gamepad, "SelectDrive"), 0, true, done });
            try
            {
                Remove(ref first);
                Assert.That(calls, Is.EqualTo(1));
                Assert.That(changed, Is.False);
                Assert.That(Enabled(actions.Gamepad), Is.True);
                second = AddPad();
                Remove(ref second);
                Assert.That(calls, Is.EqualTo(1));
            }
            finally
            {
                if (calls == 0) op.GetType().GetMethod("Cancel").Invoke(op, null);
            }
        }

        [Test]
        public void Panel_SecondPadKeepsListening_LastCancels_ReopenSavesOnce()
        {
            second = AddPad();
            Open(true);
            var active = Operation;
            Remove(ref first);
            Assert.That(Operation, Is.SameAs(active));
            Remove(ref second);
            Assert.That(Operation, Is.Null);
            Assert.That(Enabled(actions.Gamepad), Is.True);
            Assert.That(actions.EffectivePath(DrivingActionCatalog.GamepadMap, DrivingActionCatalog.SelectDrive, 0),
                Is.EqualTo("<Gamepad>/buttonNorth"));
            panel.Close();
            Assert.That(saves, Is.Zero);

            first = AddPad();
            Open(true);
            var op = Operation;
            // Supply a selected control without relying on event timing in batch mode.
            var south = first.GetType().GetProperty("buttonSouth").GetValue(first);
            op.GetType().GetMethod("AddCandidate").Invoke(op, new object[] { south, 1f, 1f });
            op.GetType().GetMethod("Complete").Invoke(op, null);
            Assert.That(actions.EffectivePath(DrivingActionCatalog.GamepadMap, DrivingActionCatalog.SelectDrive, 0),
                Is.EqualTo("<Gamepad>/buttonSouth"));
            Assert.That(Enabled(actions.Gamepad), Is.True);
            Remove(ref first);
            panel.Close();
            Assert.That(saves, Is.EqualTo(1));
        }

        [Test]
        public void DeniedBindingWriteReportsFailureAndRetrySaves()
        {
            var store = InputBindingsStore.Defaults(null);
            var path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".json");
            var tmp = path + ".tmp";
            string Status() => (string)typeof(InputBindingsPanel).GetField("m_Status", Private).GetValue(panel);
            void Assign()
            {
                Open(true);
                typeof(InputBindingsPanel).GetField("m_Save", Private).SetValue(panel,
                    (Action)(() => actions.SaveTo(store, path)));
                var op = Operation;
                var south = first.GetType().GetProperty("buttonSouth").GetValue(first);
                op.GetType().GetMethod("AddCandidate").Invoke(op, new object[] { south, 1f, 1f });
                op.GetType().GetMethod("Complete").Invoke(op, null);
            }
            try
            {
                actions.SetOverride(DrivingActionCatalog.GamepadMap, DrivingActionCatalog.ParkingBrake, 0, "<Gamepad>/buttonWest");
                actions.SaveTo(store, path);
                string before = System.IO.File.ReadAllText(path);
                System.IO.Directory.CreateDirectory(tmp);
                Assign();
                Assert.AreEqual(before, System.IO.File.ReadAllText(path));
                StringAssert.Contains("Nie zapisano", Status());
                panel.Close();
                System.IO.Directory.Delete(tmp);
                Assign();
                Assert.AreEqual("Zapisano.", Status());
                Assert.AreEqual(actions.SaveOverrides(), InputBindingsStore.LoadFromFile(path, null).OverridesJson);
            }
            finally
            {
                if (System.IO.Directory.Exists(tmp)) System.IO.Directory.Delete(tmp);
                System.IO.File.Delete(tmp);
                System.IO.File.Delete(path);
            }
        }

        [Test]
        public void Keyboard_PadRemovalKeepsListening_CloseRestoresMap()
        {
            Open(false);
            var active = Operation;
            Remove(ref first);
            Assert.That(Operation, Is.SameAs(active));
            Assert.That(Enabled(actions.Keyboard), Is.False);
            panel.Close();
            Assert.That(Enabled(actions.Keyboard), Is.True);
            Assert.That(saves, Is.Zero);
        }
    }
}
