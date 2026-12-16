using System.Collections;
using System.Collections.Generic;
using Game.UI.Skins;
using Game.UI.Skins.M16;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Game.Tests
{
    public sealed class Wave25B624Tests
    {
        // WORKING_VALUE: syntetyczne kwoty celów w PLN.
        [UnityTest]
        public IEnumerator TrailingComma() => RoundTrip(null, "123,", "45");

        [UnityTest]
        public IEnumerator FirstGroszDigit() => RoundTrip(null, "123,4", "5");

        [UnityTest]
        public IEnumerator ClearedExistingGoal() => RoundTrip(90m, "", "123,45");

        static IEnumerator RoundTrip(decimal? goal, string draft, string suffix)
        {
            var original = SkinCatalog.Current.Info.id;
            var settings = ScriptableObject.CreateInstance<PanelSettings>();
            var owner = new GameObject("B-624");
            try
            {
                SkinCatalog.Select("dysp", false);
                settings.themeStyleSheet = Resources.Load<ThemeStyleSheet>("Skins/Runtime");
                var document = owner.AddComponent<UIDocument>();
                document.panelSettings = settings;
                var host = document.rootVisualElement;
                var saves = new List<decimal>();
                var model = M16Model.Target(goal, null, amount =>
                {
                    saves.Add(amount);
                    return true;
                });
                using var binder = new M16Binder(host, model);
                yield return null;

                var field = host.Q<TextField>("amount");
                if (goal.HasValue) Assert.AreEqual("90", field.value);
                field.value = draft;
                Assert.IsEmpty(saves);

                foreach (var skin in new[] { "list", "dysp" })
                {
                    var previous = field;
                    SkinCatalog.Select(skin, false);
                    yield return null;

                    Assert.AreEqual(skin, SkinCatalog.Current.Info.id);
                    field = host.Q<TextField>("amount");
                    Assert.NotNull(field, skin);
                    Assert.AreNotSame(previous, field, skin);
                    Assert.IsNull(previous.panel, skin);
                    Assert.NotNull(field.panel, skin);
                    Assert.AreEqual(draft, field.value, skin);
                    Assert.IsEmpty(saves, skin);
                }

                field.value += suffix;
                Assert.AreEqual("123,45", field.value);
                Assert.IsEmpty(saves);
                var button = host.Q<Button>(goal.HasValue ? "action-zmien" : "action-ustaw");
                Assert.IsTrue(button.enabledInHierarchy);
                using (var submit = NavigationSubmitEvent.GetPooled())
                {
                    submit.target = button;
                    button.SendEvent(submit);
                }
                yield return null;

                CollectionAssert.AreEqual(new[] { 123.45m }, saves);
                Assert.AreEqual("Cel   123,45 PLN", host.Q<Label>("data-cel-pln").text);
            }
            finally
            {
                SkinCatalog.Select(original, false);
                Object.Destroy(owner);
                Object.Destroy(settings);
            }
        }
    }
}
