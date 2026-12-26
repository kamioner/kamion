using System.Collections;
using System.Collections.Generic;
using Game.UI.Navigation;
using Game.UI.Skins;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Game.Tests.PlayMode
{
    public sealed class Petla03Tests
    {
        [TestCase("dysp")]
        [TestCase("list")]
        public void NoFreightDoesNotAdvertiseEmptyRoutes(string skin)
        {
            var original = SkinCatalog.Current.Info.id;
            try
            {
                SkinCatalog.Select(skin, false);
                var ids = new[] { "tykocin", "monki", "s8", "wasilkow" };
                var model = new DispatchModel { ReadOffer = _ => null };
                model.Sync(ids, ids, null, Game.UI.Navigation.NavText.CargoOutside, _ => Assert.Fail());
                using var board = new DispatchBoard(model, () => { });
                board.ShowOffers();
                var root = GameObject.Find("Dispatch").GetComponent<UIDocument>().rootVisualElement;
                Assert.IsEmpty(root.Q<ScrollView>("choices").contentContainer.Query<Button>().ToList());
                Assert.AreEqual(DisplayStyle.None, root.Q(className: "document").style.display.value);
                Assert.IsTrue(root.Q<Button>("back").enabledSelf);
                Assert.AreEqual("Plan pracy", root.Q<Button>("back").text);
                Assert.AreEqual(NavText.CargoOutside, root.Q<Label>("status").text);
            }
            finally { SkinCatalog.Select(original, false); }
        }

        [TestCase("dysp")]
        [TestCase("list")]
        public void NearbyPickupReplacesTheEmptyBoardAndGuidesToThatJob(string skin)
        {
            var original = SkinCatalog.Current.Info.id;
            var host = new GameObject("Pickup");
            try
            {
                SkinCatalog.Select(skin, false);
                var nav = host.AddComponent<NavigationService>();
                var job = CareerCatalog.LoadTrips().Find("etap2-tam");
                nav.CargoOfferStatus = NavText.CargoOutside;
                nav.NearbyPickup = () => (job, 120d);
                NavTripData target = null;
                nav.GuideToPickup = selected => target = selected;
                var model = new DispatchModel();
                model.Sync(null, null, null, nav.CargoOfferStatus, _ => Assert.Fail());
                using var board = new DispatchBoard(model, () => Assert.Fail(), nav: nav);
                board.ShowOffers();
                var root = GameObject.Find("Dispatch").GetComponent<UIDocument>().rootVisualElement;
                var table = root.Q(className: "table");
                Assert.AreEqual(DisplayStyle.None, table.style.display.value);
                Assert.NotNull(table.Q<Label>("status"));
                Assert.NotNull(table.Q<Button>("back"));
                var confirm = root.Q(className: "document").Q<Button>("confirm");
                Assert.AreEqual("Prowadź", confirm.text);
                Submit(confirm);
                Assert.AreSame(job, target);
            }
            finally
            {
                Object.DestroyImmediate(host);
                SkinCatalog.Select(original, false);
            }
        }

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
                    var catalog = JsonUtility.FromJson<Game.UI.Navigation.NavTripsData>(
                        Resources.Load<TextAsset>("Nav/cargo_trips.authored").text);
                    var job = catalog.Find("dw669-palety");
                    var model = new DispatchModel();
                    var ids = new[] { job.id };
                    model.ReadOffer = _ => new DispatchModel.Offer(job.companyId, job.goalTile, "Palety", job.AgreedPln);
                    model.Sync(ids, new[] { job.label }, null, null, _ => { });
                    int calls = 0;
                    using (var board = new DispatchBoard(model, () => { }, abandon: () => calls++,
                        activeCargo: () => calls == 0 ? "jezewo-materialy" : null))
                    {
                        board.ShowOffers();
                        var doc = GameObject.Find("Dispatch").GetComponent<UIDocument>();
                        Submit(doc.rootVisualElement.Q<ScrollView>("choices").Q<Button>());
                        yield return Capture(doc, "offer");
                        var root = doc.rootVisualElement;
                        Assert.IsFalse(root.Q<Button>("confirm").enabledSelf);
                        Assert.LessOrEqual(root.Q<Button>("back").worldBound.yMax, root.Q<Label>("kind").worldBound.yMin);
                        Submit(root.Q<Button>("abandon"));
                        yield return Capture(doc, "abandon");
                        Assert.IsFalse(root.Q<Button>("confirm").enabledSelf);
                        Assert.LessOrEqual(root.Q<Button>("back").worldBound.yMax, root.Q<Label>("kind").worldBound.yMin);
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
                    // WORKING_VALUE profile balance.
                    view.ShowPaid(System.Guid.NewGuid(), job.AgreedPln, 420m, job.label);
                    StringAssert.Contains(job.label, view.Root.Q<Label>("receipt").text);
                    yield return Capture(receipt, "paid");

                    IEnumerator Capture(UIDocument doc, string stage)
                    {
                        var panel = doc.panelSettings;
                        var path = System.IO.Path.Combine(output, "truck-34.png");
                        var background = new Texture2D(2, 2);
                        if (System.IO.File.Exists(path))
                        {
                            background.LoadImage(System.IO.File.ReadAllBytes(path));
                            doc.rootVisualElement.style.backgroundImage = background;
                        }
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
                            doc.rootVisualElement.style.backgroundImage = StyleKeyword.Null;
                            Object.Destroy(background);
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

        [TestCase("dysp")]
        [TestCase("list")]
        public void NewJobReplacesAnOrdinaryRouteHiddenAfterTheScan(string skin)
        {
            var original = SkinCatalog.Current.Info.id;
            try
            {
                SkinCatalog.Select(skin, false);
                var model = new DispatchModel();
                model.ReadOffer = id => id == "job"
                    ? new DispatchModel.Offer("Firma", "Cel", "Palety", 150m) : null;
                string sent = null;
                var ids = new[] { "tykocin" };
                model.Sync(ids, ids, null, null, id => sent = id);
                using var board = new DispatchBoard(model, () => { });
                board.ShowOffers();
                model.Select("tykocin");
                ids = new[] { "tykocin", "job" };
                model.Sync(ids, new[] { "Tykocin", "Palety" }, null, null, id => sent = id);
                board.Refresh();
                Assert.IsTrue(model.Confirm());
                Assert.AreEqual("job", sent);
            }
            finally { SkinCatalog.Select(original, false); }
        }

        [UnityTest]
        public IEnumerator FirstRouteFitsAboveTheOffer()
        {
            var model = new DispatchModel();
            var ids = new[] { "etap2-powrot" };
            model.Sync(ids, new[] { "Opakowania zwrotne" }, null, null, _ => { });
            model.ReadOffer = _ => new DispatchModel.Offer("Firma", "Cel", "Palety", 246m);
            using var board = new DispatchBoard(model, () => { });
            board.ShowOffers(ids[0]);
            var root = GameObject.Find("Dispatch").GetComponent<UIDocument>().rootVisualElement;
            yield return null;
            yield return null;
            var card = root.Q(className: "document").layout;
            var chart = root.Q(className: "chart").layout;
            Assert.Greater(chart.height, 0);
            Assert.AreEqual(card.xMin, chart.xMin, 1);
            Assert.Less(chart.yMax, card.yMin);
        }

        [TestCase("dysp")]
        [TestCase("list")]
        public void FirstJobShowsOnlyItsCard(string skin)
        {
            var original = SkinCatalog.Current.Info.id;
            try
            {
                SkinCatalog.Select(skin, false);
                var model = new DispatchModel();
                var ids = new[] { "other", "job" };
                model.Sync(ids, ids, null, null, _ => { });
                using var board = new DispatchBoard(model, () => { });
                var root = GameObject.Find("Dispatch").GetComponent<UIDocument>().rootVisualElement;
                board.ShowOffers("job");
                Assert.AreEqual("job", model.Selected);
                Assert.AreEqual(DisplayStyle.None, root.Q<Button>("back").parent.style.display.value);
                Assert.IsTrue(root.Q<Button>("confirm").enabledSelf);
                board.ShowOffers();
                Assert.AreEqual("Zlecenia", root.Q(className: "table").Q<Label>().text);
            }
            finally { SkinCatalog.Select(original, false); }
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
                Submit(root.Q<ScrollView>("choices").Query<Button>().ToList()[0]);
                foreach (var skin in new[] { "dysp", "list" })
                {
                    SkinCatalog.Select(skin, false);
                    yield return null;
                    Assert.AreEqual("job", model.Selected);
                    var column = root.Q(className: "columns").Q<Label>(className: "service");
                    Assert.AreEqual("Oferta", column.text, "This column contains a fare or a route type");
                    Assert.AreEqual("12,34 zł", root.Q<ScrollView>("choices").Q<Label>("service").text);
                    StringAssert.Contains("Cel", root.Q<Label>("to").text);
                    Assert.AreEqual("Palety", root.Q<Label>("freight").text);
                    StringAssert.Contains("Test", root.Q<Label>("terms").text);
                    Assert.AreEqual("12,34 zł", root.Q<Label>("amount").text);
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
