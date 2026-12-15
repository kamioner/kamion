using System.Collections;
using System.Collections.Generic;
using Game.UI;
using Game.UI.Skins;
using Game.UI.Skins.M01;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Game.Tests
{
    public sealed class Wave25B628Tests
    {
        [UnityTest]
        public IEnumerator LatestCareerErrorSurvivesSkinChangesUntilSuccess()
        {
            // WORKING_VALUE: syntetyczne dane i odpowiedzi formularza.
            const string driver = " Ewa ";
            const string company = " Przewozy testowe ";
            string[] replies = { "Kierowca już istnieje.", "Nazwa firmy jest zajęta.", null };
            var calls = new List<(string driver, string company)>();
            string original = SkinCatalog.Current.Info.id;
            var panel = ScriptableObject.CreateInstance<PanelSettings>();
            var host = new GameObject("B-628");
            try
            {
                SkinCatalog.Select("dysp", false);
                panel.themeStyleSheet = Resources.Load<ThemeStyleSheet>("Skins/Runtime");
                host.SetActive(false);
                var document = host.AddComponent<UIDocument>();
                document.panelSettings = panel;
                host.SetActive(true);
                var root = document.rootVisualElement;
                var model = new MenuModel(StartMenuOptions.Load())
                {
                    CreateCareer = (name, firm) =>
                    {
                        calls.Add((name, firm));
                        return replies[calls.Count - 1];
                    }
                };
                using var binder = new MenuBinder(root, model);
                yield return null;

                void Press(string id)
                {
                    var button = Skin.Require<Button>(root, "action-" + id);
                    Assert.IsTrue(button.enabledInHierarchy, id);
                    button.Focus();
                    using var submit = NavigationSubmitEvent.GetPooled();
                    submit.target = button;
                    button.SendEvent(submit);
                }

                TextField Driver() => Skin.Require<TextField>(root, "data-kierowca");
                TextField Company() => Skin.Require<TextField>(root, "data-nazwa-jednej-firmy");
                Label Error() => Skin.Require<Label>(root, "error");

                Press("profile");
                Press("dodaj");
                Driver().value = driver;
                Company().value = company;
                for (int attempt = 1; attempt <= 2; attempt++)
                {
                    string skin = attempt == 1 ? "list" : "dysp";
                    Press("utworz");
                    Assert.AreEqual(attempt, calls.Count);
                    Assert.AreEqual((driver.Trim(), company.Trim()), calls[attempt - 1]);
                    var previous = Error();
                    Assert.AreEqual(replies[attempt - 1], previous.text);
                    SkinCatalog.Select(skin, false);
                    yield return null;

                    var current = Error();
                    Debug.Log($"B-628 {skin} error='{current.text}' CreateCareer={calls.Count}");
                    Assert.AreEqual(skin, SkinCatalog.Current.Info.id);
                    Assert.AreNotSame(previous, current);
                    Assert.IsNull(previous.panel);
                    Assert.AreSame(root.panel, current.panel);
                    Assert.IsTrue(current.visible);
                    Assert.Greater(current.worldBound.height, 0f);
                    Assert.AreEqual(replies[attempt - 1], current.text);
                    Assert.AreEqual(driver, Driver().value);
                    Assert.AreEqual(company, Company().value);
                    Assert.AreEqual(attempt, calls.Count);
                }

                Press("utworz");
                yield return null;
                Assert.AreEqual(3, calls.Count);
                Assert.AreEqual((driver.Trim(), company.Trim()), calls[2]);
                Assert.AreEqual(Page.Profiles, binder.Current);
                Press("dodaj");
                yield return null;
                Debug.Log($"B-628 nowy formularz error='{Error().text}' CreateCareer={calls.Count}");
                Assert.AreEqual("", Error().text);
                Assert.AreEqual("", Driver().value);
                Assert.AreEqual("", Company().value);
                Assert.AreEqual(3, calls.Count);
            }
            finally
            {
                SkinCatalog.Select(original, false);
                Object.Destroy(host);
                Object.Destroy(panel);
            }
        }
    }
}
