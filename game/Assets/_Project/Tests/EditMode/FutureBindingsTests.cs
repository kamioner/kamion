using System.Collections.Generic;
using System.Text.RegularExpressions;
using Game.Controls;
using Game.Core.Settings;
using NUnit.Framework;

namespace Game.Tests
{
    public class FutureBindingsTests
    {
        const string Bindings = "{\"bindings\":[{\"action\":\"Drive/Turn\",\"id\":\"demo\",\"path\":\"<Keyboard>/a\"}]}";

        [Test]
        public void FutureEnvelopeSurvivesTwoEdits()
        {
            var original = InputBindingsStore.Defaults(null);
            original.OverridesJson = Bindings;
            string json = original.ToJson().Replace("\"schema\":1",
                "\"schema\":42,\"extra\":{\"id\":9007199254740993},\"items\":[true,null,{\"x\":2}],\"label\":\"a\\\"},b\"");
            foreach (float scale in new[] { 1.25f, 1.5f })
            {
                var store = InputBindingsStore.FromJson(json, null);
                store.Tuning.KeySteerScale = scale;
                json = store.ToJson();
                var fields = UserJson.ReadObjectOrNull(json);
                Assert.That(fields["schema"], Is.EqualTo(42d));
                StringAssert.Contains("9007199254740993", json);
                Assert.That(((Dictionary<string, object>)fields["extra"]).ContainsKey("id"), Is.True);
                var items = (List<object>)fields["items"];
                Assert.That(items[0], Is.True);
                Assert.That(items[1], Is.Null);
                Assert.That(((Dictionary<string, object>)items[2])["x"], Is.EqualTo(2d));
                Assert.That(fields["label"], Is.EqualTo("a\"},b"));
                foreach (string key in fields.Keys)
                    Assert.That(Regex.Matches(json, "\"" + key + "\"\\s*:").Count, Is.EqualTo(1), key);
                var loaded = InputBindingsStore.FromJson(json, null);
                Assert.That(loaded.Schema, Is.EqualTo(42));
                Assert.That(loaded.Tuning.KeySteerScale, Is.EqualTo(scale));
                Assert.That(loaded.OverridesJson, Is.EqualTo(Bindings));
            }
        }

        [Test]
        public void BareBindingsMigrateOnce()
        {
            var store = InputBindingsStore.FromJson(Bindings, null);
            for (int i = 0; i < 2; i++)
            {
                var json = store.ToJson();
                Assert.That(UserJson.ReadObjectOrNull(json)["schema"], Is.EqualTo((double)InputBindingsStore.CurrentSchema));
                store = InputBindingsStore.FromJson(json, null);
                Assert.That(store.OverridesJson, Is.EqualTo(Bindings));
            }
        }
    }
}
