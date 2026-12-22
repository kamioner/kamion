using System.Collections;
using System.Collections.Generic;
using Game.UI.Skins;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Game.Tests.PlayMode
{
    public sealed class Petla03Tests
    {
        [UnityTest]
        public IEnumerator CaptureDeliveryScreens()
        {
            var output = System.Environment.GetEnvironmentVariable("KAMION_D105_CAPTURE");
            if (string.IsNullOrEmpty(output)) Assert.Ignore("Set KAMION_D105_CAPTURE to export panels.");
            System.IO.Directory.CreateDirectory(output);
            var original = SkinCatalog.Current.Info.id;
            try
            {
                foreach (var skin in new[] { "dysp", "list" })
                {
                    SkinCatalog.Select(skin, false);
                    // WORKING_VALUE — synthetic offer and receipt for visual QA.
                    var model = new DispatchModel();
                    var ids = new[] { "job" };
                    model.ReadOffer = _ => new DispatchModel.Offer("Magazyn", "Rampa A", "Palety", 100m);
                    model.Sync(ids, ids, null, null, _ => { });
                    int calls = 0;
                    using (var board = new DispatchBoard(model, () => { }, abandon: () => calls++,
                        activeCargo: () => calls == 0 ? "active" : null))
                    {
                        board.ShowOffers();
                        var doc = GameObject.Find("Dispatch").GetComponent<UIDocument>();
                        Submit(doc.rootVisualElement.Q<ScrollView>("choices").Q<Button>());
                        yield return Capture(doc, "offer");
                        var root = doc.rootVisualElement;
                        Submit(root.Q<Button>("abandon"));
                        yield return Capture(doc, "abandon");
                        Submit(root.Q<Button>("abandon-cancel"));
                        Assert.Zero(calls);
                        Submit(root.Q<Button>("abandon"));
                        Assert.Zero(calls);
                        Submit(root.Q<Button>("abandon"));
                        Assert.AreEqual(1, calls);
                        Assert.IsNull(root.Q<Button>("abandon"));
                    }
                    using var view = new DeliveryReceiptView(() => { });
                    view.ShowReady();
                    var receipt = GameObject.Find("Rozładunek").GetComponent<UIDocument>();
                    yield return Capture(receipt, "ready");
                    view.ShowPaid(System.Guid.NewGuid(), 100m, 420m);
                    yield return Capture(receipt, "paid");

                    IEnumerator Capture(UIDocument doc, string stage)
                    {
                        var panel = doc.panelSettings;
                        var target = new RenderTexture(1920, 1080, 24);
                        var pixels = new Texture2D(target.width, target.height, TextureFormat.RGBA32, false);
                        try
                        {
                            panel.clearColor = true;
                            panel.targetTexture = target;
                            for (int i = 0; i < 5; i++) yield return null;
                            var prev = RenderTexture.active;
                            try
                            {
                                RenderTexture.active = target;
                                pixels.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
                            }
                            finally { RenderTexture.active = prev; }
                            System.IO.File.WriteAllBytes(System.IO.Path.Combine(output, $"{skin}-{stage}.png"),
                                pixels.EncodeToPNG());
                        }
                        finally
                        {
                            panel.targetTexture = null;
                            Object.Destroy(pixels);
                            Object.Destroy(target);
                        }
                    }
                }
            }
            finally { SkinCatalog.Select(original, false); }
        }


        static void Submit(Button button)
        {
            using var submit = NavigationSubmitEvent.GetPooled();
            submit.target = button;
            button.SendEvent(submit);
        }

        [UnityTest]
        public IEnumerator SkinChangePreservesTermsAndRejectedSelection()
        {
            var original = SkinCatalog.Current.Info.id;
            var requests = new List<string>();
            var ids = new[] { "gps", "job" };
            var model = new DispatchModel();
            model.ReadOffer = id => id == "job"
                ? new DispatchModel.Offer("Test", "Cel", "Palety", 12.34m) : null;
            model.Sync(ids, ids, null, null, requests.Add);
            bool closed = false;
            try
            {
                SkinCatalog.Select("dysp", false);
                using var board = new DispatchBoard(model, () => closed = true);
                board.ShowOffers();
                yield return null;
                var root = GameObject.Find("Dispatch").GetComponent<UIDocument>().rootVisualElement;
                Submit(root.Q<ScrollView>("choices").Query<Button>().ToList()[1]);
                foreach (var skin in new[] { "dysp", "list" })
                {
                    SkinCatalog.Select(skin, false);
                    yield return null;
                    Assert.AreEqual("job", model.Selected);
                    Assert.AreEqual("Cel", root.Q<Label>("end").text);
                    Assert.AreEqual("Palety", root.Q<Label>("freight").text);
                    StringAssert.Contains("Test", root.Q<Label>("terms").text);
                    StringAssert.Contains("12,34 zł", root.Q<Label>("terms").text);
                }
                Assert.IsEmpty(requests);
                Submit(root.Q<Button>("confirm"));
                Assert.IsFalse(closed);
                Assert.IsFalse(model.Confirm());
                model.Sync(ids, ids, null, null, requests.Add);
                board.Refresh();
                StringAssert.Contains("Nie przyjęto", root.Q<Label>("status").text);
                Submit(root.Q<Button>("confirm"));
                CollectionAssert.AreEqual(new[] { "job", "job" }, requests);
                model.Sync(ids, ids, "job", null, requests.Add);
                Assert.IsTrue(model.Accepted);
            }
            finally { SkinCatalog.Select(original, false); }
        }
    }
}
