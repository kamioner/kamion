using System.Collections;
using System.Linq;
using Game.UI;
using Game.UI.Skins;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Game.Tests
{
    public sealed class Wave27B720Tests
    {
        enum Exit { Escape, Back, Confirm, ConfirmLast }

        [UnityTest] public IEnumerator Dyspozytornia() => Exercise("dysp");
        [UnityTest] public IEnumerator ListPrzewozowy() => Exercise("list");

        static IEnumerator Exercise(string id)
        {
            var skin = SkinCatalog.Items.Single(item => item.Info.id == id);
            var settings = ScriptableObject.CreateInstance<PanelSettings>();
            var host = new GameObject("B-720");
            host.SetActive(false);
            var document = host.AddComponent<UIDocument>();
            document.panelSettings = settings;
            host.SetActive(true);
            try
            {
                yield return null;
                var root = document.rootVisualElement;
                Assert.That(root.panel, Is.Not.Null);
                using var focus = new Wave27CancelFocus(root,
                    () => root.Q<ScrollView>("choices").Query<Button>(className: "trip").ToList(),
                    () => root.Q<Button>("back"));

                foreach (Exit exit in System.Enum.GetValues(typeof(Exit)))
                {
                    // WORKING_VALUE: synthetic course IDs and ordering, including unavailable rows.
                    int closes = 0, submits = 0;
                    Button Build(bool removed)
                    {
                        root.Clear();
                        var tree = skin.Create("Offers");
                        root.Add(tree);
                        var list = tree.Q<ScrollView>("choices");
                        Button Row(string key)
                        {
                            var button = new Button(() => submits++) { name = key, text = key };
                            button.AddToClassList("trip");
                            list.Add(button);
                            return button;
                        }
                        tree.Q<Button>("back").clicked += () => submits++;
                        Row("disabled").SetEnabled(false);
                        Row("hidden").style.display = DisplayStyle.None;
                        if (!removed || exit != Exit.ConfirmLast) Row("first");
                        return removed ? null : Row("origin");
                    }

                    var trigger = Build(false);
                    yield return null;
                    trigger.Focus();
                    Assert.That(root.panel.focusController.focusedElement, Is.SameAs(trigger));
                    var modal = new VisualElement();
                    var back = new Button { text = "Wróć" };
                    var accept = new Button { text = "Potwierdź" };
                    modal.Add(back);
                    modal.Add(accept);
                    bool confirmed = exit == Exit.Confirm || exit == Exit.ConfirmLast;
                    focus.Open(trigger, modal, back, accept, removed =>
                    {
                        closes++;
                        Assert.That(removed, Is.EqualTo(confirmed));
                        Build(removed);
                    });
                    root.Add(modal);
                    yield return null;
                    var action = confirmed ? accept : back;
                    action.Focus();
                    Assert.That(root.panel.focusController.focusedElement, Is.SameAs(action));
                    if (exit == Exit.Escape)
                    {
                        using var esc = KeyDownEvent.GetPooled(new Event { type = EventType.KeyDown, keyCode = KeyCode.Escape });
                        action.SendEvent(esc);
                    }
                    else Submit(action);

                    // WORKING_VALUE: allow layout and the scheduled focus change to run.
                    yield return null;
                    yield return null;
                    Assert.That(closes, Is.EqualTo(1), exit.ToString());
                    Assert.That(submits, Is.Zero);
                    string expected = !confirmed ? "origin" : exit == Exit.ConfirmLast ? "back" : "first";
                    var focused = root.panel.focusController.focusedElement as Button;
                    Assert.That(focused, Is.SameAs(root.Q<Button>(expected)), exit.ToString());
                    Assert.That(focused, Is.Not.SameAs(trigger));
                    Submit(focused);
                    yield return null;
                    Assert.That(submits, Is.EqualTo(1));
                    Assert.That(closes, Is.EqualTo(1));
                }
            }
            finally
            {
                Object.Destroy(host);
                Object.Destroy(settings);
            }
        }

        // UI Toolkit receives Enter as a navigation submit.
        static void Submit(Button target)
        {
            using var evt = NavigationSubmitEvent.GetPooled();
            target.SendEvent(evt);
        }
    }
}

