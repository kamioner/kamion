using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Game.UI.Skins;
using Game.UI.Skins.M12;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Game.Tests
{
    public sealed class Wave25B626Tests
    {
        const string Close = "action-zamknij", History = "action-historia";

        // Reproduce the UI Toolkit event stream at the focused element. In batchmode
        // a queued keyboard device state need not reach the runtime panel.
        static IEnumerator Press(VisualElement root, KeyCode key, bool shift = false)
        {
            var target = root.panel.focusController.focusedElement as VisualElement;
            Assert.NotNull(target, $"No focus before {key}");
            var modifiers = shift ? EventModifiers.Shift : EventModifiers.None;
            using (var down = KeyDownEvent.GetPooled('\0', key, modifiers))
                target.SendEvent(down);

            // InputSystemProvider maps Tab using the current Shift state.
            if (key == KeyCode.Tab)
            {
                var direction = shift ? NavigationMoveEvent.Direction.Previous : NavigationMoveEvent.Direction.Next;
                using var move = NavigationMoveEvent.GetPooled(direction, modifiers);
                target.SendEvent(move);
            }
            else
            {
                Assert.AreEqual(KeyCode.Return, key);
                using var submit = NavigationSubmitEvent.GetPooled(modifiers);
                target.SendEvent(submit);
            }
            yield return null;
            var recipient = root.panel.focusController.focusedElement as VisualElement ?? root;
            using (var up = KeyUpEvent.GetPooled('\0', key, modifiers))
                recipient.SendEvent(up);
            yield return null;
            yield return null;
        }

        static string ReadLayout(VisualElement root)
        {
            var fields = root.Query<Label>().ToList()
                .Where(l => l.name == "data-pln" || l.name == "data-koszt" || l.name == "data-wynik")
                .OrderBy(l => l.worldBound.yMin).ThenBy(l => l.worldBound.xMin).ToArray();
            foreach (var field in fields)
            {
                Assert.Greater(field.worldBound.height, 0f, field.name);
                Assert.Greater(field.worldBound.width, 0f, field.name);
                Assert.AreEqual(Visibility.Visible, field.resolvedStyle.visibility, field.name);
            }
            string order = string.Join(" > ", fields.Select(l => l.name));
            Debug.Log($"B626 layout {SkinCatalog.Current.Info.id}: {order}");
            Assert.AreEqual("data-pln > data-koszt > data-wynik", order);
            CollectionAssert.AreEqual(new[] { "480,00 PLN", "78,00 PLN", "402,00 PLN" },
                fields.Select(l => l.text).ToArray());
            return order;
        }

        [UnityTest]
        public IEnumerator EnterHistory() => Check(true);

        [UnityTest]
        public IEnumerator EnterClose() => Check(false);

        static IEnumerator Check(bool history)
        {
            string original = SkinCatalog.Current.Info.id;
            var settings = ScriptableObject.CreateInstance<PanelSettings>();
            var owner = new GameObject("B626");
            try
            {
                settings.themeStyleSheet = Resources.Load<ThemeStyleSheet>("Skins/Runtime");
                var document = owner.AddComponent<UIDocument>();
                document.panelSettings = settings;
                var root = document.rootVisualElement;
                yield return null;
                string baseline = null;
                var errors = new List<string>();
                foreach (string id in new[] { "dysp", "list" })
                {
                    SkinCatalog.Select(id == "dysp" ? "list" : "dysp", false);
                    int closed = 0, visits = 0;
                    // WORKING_VALUE: synthetic freight and cost, same as SkinM12.
                    using var binder = new M12Binder(root, M12Model.Receipt(480m, 78m),
                        () => closed++, () => visits++);
                    yield return null;
                    var old = root.Q<Label>("data-wynik");
                    Assert.NotNull(old);
                    SkinCatalog.Select(id, false);
                    yield return null;
                    yield return null;
                    Assert.AreEqual(id, SkinCatalog.Current.Info.id);
                    Assert.IsNull(old.panel);
                    Assert.AreNotSame(old, root.Q<Label>("data-wynik"));
                    var trace = new List<string> { ReadLayout(root) };

                    void Record(string step, string expected)
                    {
                        var focus = root.panel.focusController.focusedElement as VisualElement;
                        var entry = $"{step}={focus?.name ?? "<none>"}";
                        trace.Add(entry);
                        if (focus == null || focus != root.Q<Button>(expected))
                            errors.Add($"{id} {entry}, expected {expected}");
                    }

                    Record("start", Close);
                    foreach (bool reverse in new[] { false, true })
                    {
                        foreach (string expected in new[] { History, Close })
                        {
                            yield return Press(root, KeyCode.Tab, reverse);

                            Record(reverse ? "Shift+Tab" : "Tab", expected);
                        }
                    }
                    if (history)
                    {
                        yield return Press(root, KeyCode.Tab);
                        Record("Tab", History);
                    }
                    Assert.AreEqual(0, visits + closed, id);
                    yield return Press(root, KeyCode.Return);
                    var line = string.Join(", ", trace);
                    Debug.Log($"B626 {id} {line}, Enter historia={visits} zamknij={closed}");
                    if (visits != (history ? 1 : 0) || closed != (history ? 0 : 1))
                        errors.Add($"{id} Enter history={history}: historia={visits}, zamknij={closed}");
                    if ((root.Q<Button>(Close) != null) != history)
                        errors.Add($"{id} unexpected receipt visibility after Enter");
                    if (baseline != null && baseline != line) errors.Add($"{baseline} vs {line}");
                    baseline = line;
                }
                Assert.IsEmpty(errors, string.Join("\n", errors));
            }
            finally
            {
                SkinCatalog.Select(original, false);
                UnityEngine.Object.Destroy(owner);
                UnityEngine.Object.Destroy(settings);
            }
        }
    }
}
