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
            var state = SystemApi.Assembly.GetType("UnityEngine.InputSystem.LowLevel.GamepadState", true);
            var press = state.GetMethod("WithButton");
            var south = Enum.Parse(press.GetParameters()[0].ParameterType, "South");
            var input = press.Invoke(Activator.CreateInstance(state), new[] { south, (object)true });
            SystemApi.GetMethods().Single(m => m.Name == "QueueStateEvent" && m.IsGenericMethod)
                .MakeGenericMethod(state).Invoke(null, new[] { first, input, (object)(-1d) });
            SystemApi.GetMethod("Update", Type.EmptyTypes).Invoke(null, null);
            op.GetType().GetMethod("Complete").Invoke(op, null);
            Assert.That(actions.EffectivePath(DrivingActionCatalog.GamepadMap, DrivingActionCatalog.SelectDrive, 0),
                Is.EqualTo("<Gamepad>/buttonSouth"));
            Assert.That(Enabled(actions.Gamepad), Is.True);
            Remove(ref first);
            panel.Close();
            Assert.That(saves, Is.EqualTo(1));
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
