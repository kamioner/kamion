using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Game.UI.Settings;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Game.Tests
{
    public class SettingsFocusTests
    {
        const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
        PcSettingsPanel panel;
        EventSystem previous;
        int originalTab;

        List<Selectable[]> Rows => (List<Selectable[]>)typeof(PcSettingsPanel)
            .GetField("m_Rows", Private).GetValue(panel);

        [SetUp]
        public void Open()
        {
            previous = EventSystem.current;
            panel = PcSettingsPanel.Create(null);
            originalTab = panel.Tab;
        }

        [TearDown]
        public void Close()
        {
            if (panel != null)
            {
                panel.ShowTab(originalTab);
                Object.DestroyImmediate(panel.gameObject);
            }
            if (previous == null && EventSystem.current != null)
                Object.DestroyImmediate(EventSystem.current.gameObject);
        }

        void InvokePanel(string method) =>
            typeof(PcSettingsPanel).GetMethod(method, Private).Invoke(panel, null);

        static void Check(IEnumerable<Selectable> controls, string stage)
        {
            var active = controls.Where(b => b.IsActive() && b.IsInteractable()).ToList();
            var es = EventSystem.current;
            var start = es.currentSelectedGameObject;
            Assert.IsNotNull(start, stage);
            var reached = new List<Selectable> { start.GetComponent<Selectable>() };
            for (int i = 0; i < reached.Count; i++)
            {
                var item = reached[i];
                Assert.Contains(item, active, stage);
                foreach (var direction in new[] { MoveDirection.Up, MoveDirection.Down, MoveDirection.Left, MoveDirection.Right })
                {
                    es.SetSelectedGameObject(item.gameObject);
                    item.OnMove(new AxisEventData(es) { moveDir = direction });
                    var next = es.currentSelectedGameObject.GetComponent<Selectable>();
                    if (!reached.Contains(next)) reached.Add(next);
                }
            }
            es.SetSelectedGameObject(start);
            Debug.Log($"[B-188] {stage} reached={reached.Count}/{active.Count}");
            CollectionAssert.AreEquivalent(active, reached, stage);
        }

        void CheckPanel(string stage) => Check(Rows.SelectMany(row => row), stage);

        [Test]
        public void GraphicsSkipsDisabledRowsAndRecoversAfterApplyBecomesClean()
        {
            panel.ShowTab(0);
            CheckPanel("initial");
            var sync = Rows[3];
            foreach (var option in sync)
            {
                option.GetComponent<Button>().onClick.Invoke();
                CheckPanel("vsync=" + panel.Pending.vsync);
            }
            panel.Pending.vsync = !panel.Applied.vsync;
            InvokePanel("RefreshAll");
            var footer = Rows.Last();
            footer.Last().Select();
            // Reproduce the clean refresh after Apply without writing user settings.
            panel.Pending.vsync = panel.Applied.vsync;
            InvokePanel("RefreshAll");
            Assert.AreEqual(footer[1].gameObject, EventSystem.current.currentSelectedGameObject);
            CheckPanel("clean");
        }

        [UnityEngine.TestTools.UnityTest]
        public System.Collections.IEnumerator CancelReturnsToUnderlyingMenu()
        {
            var menu = new GameObject("Menu", typeof(RectTransform), typeof(Button));
            var button = menu.GetComponent<Button>();
            try
            {
                Game.UI.Layout.UiFocus.Push(button, menu, false);
                Game.UI.Layout.UiFocus.Push(panel, panel.FirstItem, true);
                panel.Pending.vsync = !panel.Applied.vsync;
                InvokePanel("RefreshAll");
                panel.Cancel();
                yield return null;
                Assert.AreEqual(menu, EventSystem.current.currentSelectedGameObject);
            }
            finally
            {
                Game.UI.Layout.UiFocus.Pop(button, false);
                Object.DestroyImmediate(menu);
            }
        }

        [Test]
        public void VolumeLimitsAndDialogKeepFocusInScope()
        {
            for (int tab = 0; tab < 5; tab++)
            {
                panel.ShowTab(tab);
                CheckPanel("tab=" + tab);
            }
            foreach (var option in Rows[1])
            {
                option.GetComponent<Button>().onClick.Invoke();
                CheckPanel("mirrors=" + option.name);
            }
            panel.ShowTab(2);
            foreach (int side in new[] { 0, 1 })
            {
                panel.Pending.volumes.master = side;
                Rows[1][side].GetComponent<Button>().onClick.Invoke();
                CheckPanel("volume=" + side);
            }
            InvokePanel("OpenConfirm");
            InvokePanel("RefreshAll");
            var dialog = (GameObject)typeof(PcSettingsPanel).GetField("m_Dialog", Private).GetValue(panel);
            Check(dialog.GetComponentsInChildren<Selectable>(), "confirm");
            // OpenConfirm alone creates no desktop preview, so KeepDisplay would return immediately.
            // Exercise the matching UI close without writing the player's display settings.
            typeof(PcSettingsPanel).GetMethod("CloseConfirm", Private).Invoke(panel, new object[] { true });
            Assert.IsFalse(dialog.activeSelf);
            Assert.AreEqual(panel.FirstItem, EventSystem.current.currentSelectedGameObject);
            CheckPanel("dialog closed");
        }
    }
}
