using System;
using System.Linq;
using Game.UI.Skins;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UIElements;

namespace Game.Tests
{
    public sealed class Wave26B722Tests
    {
        const string Field = "back";

        // WORKING_VALUE: syntetyczna skórka i drzewa dla kontraktu Base/back.
        [TestCase("Button", "poprawne pole")]
        [TestCase("", "brak kontrolki")]
        [TestCase("Button, Button", "powtórzona nazwa")]
        [TestCase("Label", "niewłaściwy typ")]
        public void DiagnoseBinding(string controls, string expectedReason)
        {
            var tree = new VisualElement();
            foreach (var type in controls.Split(new[] { ", " }, StringSplitOptions.RemoveEmptyEntries))
            {
                VisualElement control = type == nameof(Button) ? new Button() : new Label();
                control.name = Field;
                tree.Add(control);
            }

            var matches = tree.Query<VisualElement>(Field).ToList();
            string reason = matches.Count == 0 ? "brak kontrolki" :
                matches.Count > 1 ? "powtórzona nazwa" :
                matches[0] is Button ? "poprawne pole" : "niewłaściwy typ";
            string types = string.Join(", ", matches.Select(element => element.GetType().Name));
            string diagnosis = $"WORKING_VALUE | ID=proba722 | widok=Base | pole={Field} | " +
                $"oczekiwano={nameof(Button)} | znaleziono={matches.Count} [{types}] | {reason}";

            Button result = null;
            FormatException error = null;
            try { result = Skin.Require<Button>(tree, Field); }
            catch (FormatException exception) { error = exception; }

            Debug.Log($"Katalog (Require): {error?.Message ?? "bez wyjątku"}\nDiagnoza testu: {diagnosis}");
            Assert.AreEqual(expectedReason, reason, diagnosis);
            if (expectedReason == "poprawne pole")
            {
                Assert.IsNull(error, diagnosis);
                Assert.AreSame(matches.Single(), result, diagnosis);
            }
            else
                Assert.AreEqual(Field, error?.Message, diagnosis);
        }

        [Test]
        public void DiscoverSkinsAndResolveInheritedBase()
        {
            var messages = new System.Collections.Generic.List<string>();
            var skins = SkinCatalog.Discover(messages.Add);
            Debug.Log("Katalog (Discover): " + (messages.Count == 0 ? "bez zgłoszeń" : string.Join("\n", messages)));
            Assert.IsEmpty(messages, string.Join("\n", messages));
            var dysp = skins.First();
            Assert.AreEqual("dysp", dysp.Info.id);
            var list = skins.Single(skin => skin.Info.id == "list");
            Assert.AreEqual(dysp.Info.id, list.Info.fallback);
            Assert.IsNull(Resources.Load<VisualTreeAsset>(list.Root + "Base"));
            Assert.IsNotNull(Resources.Load<VisualTreeAsset>(dysp.Root + "Base"));
            Assert.IsNotNull(Resources.Load<VisualTreeAsset>(list.Root + "Offers"));

            foreach (var skin in new[] { dysp, list })
            foreach (var view in new[] { "Base", "Offers" })
            {
                string source = skin == list && view == "Base" ? dysp.Info.id : skin.Info.id;
                string context = $"ID={skin.Info.id} | widok={view} | źródło={source}";
                Assert.DoesNotThrow(() => Skin.Require<Button>(skin.Create(view), Field), context);
                Debug.Log($"Diagnoza testu: {context} | pole={Field} | oczekiwano=Button | znaleziono=1 [Button]");
            }
        }
    }
}
