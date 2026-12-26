using System;
using System.Collections;
using System.IO;
using Game.Core;
using Game.Gameplay;
using Game.UI.Navigation;
using Game.UI.Skins;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Game.Tests
{
    public sealed class Petla06ReceiptTests
    {
        [UnityTest]
        public IEnumerator ClosePickupHintAfterDocumentHasGone()
        {
            using var view = new PayoutView(() => { }, () => { }, () => { });
            view.ShowHint("Załadunek za 20 m", false);
            foreach (var doc in UnityEngine.Object.FindObjectsByType<UIDocument>(FindObjectsSortMode.None))
                if (doc.rootVisualElement == view.Root) UnityEngine.Object.Destroy(doc.gameObject);
            yield return null;
            view.Hide();
            Assert.IsFalse(view.Visible);
        }

        [UnityTest]
        public IEnumerator WrappedPayoutClearsDrivingControlsAt720p()
        {
            var original = SkinCatalog.Current.Info.id;
            try
            {
                using var view = new PayoutView(() => { }, () => { }, () => { });
                // PanelSettings uses a 1920 x 1080 reference frame at both resolutions.
                view.Root.style.width = 1920;
                view.Root.style.height = 1080;
                view.ShowCard(new PayoutCard
                {
                    JustPaid = true, Payment = 246m, Company = "Moja firma", Balance = 214.15m, Saved = true,
                    Course = "Opakowania zwrotne · zakład przy DW678 → magazyn przy węźle Wiadukt",
                    Freight = "24 t ładunku", FuelLitres = 4.9m, FuelCost = 31.85m, Km = 10.2, Seconds = 1980,
                    DockResult = "Naczepę ustawił placowy.",
                    Client = "Składnica Podwiadukt", ClientPaid = 1, ClientNeeded = 3,
                    ClientOffer = "Pełny zestaw opakowań → magazyn przy węźle Wiadukt", ClientOfferPay = 295m,
                    NextTitle = "Palety → zakład przy DW678", NextPay = 251m, NextMetres = 20, WayBack = true,
                    NextClient = "Skrzyniarnia Zagajna", NextAbout = "Składa skrzynie i naprawia palety. Rampa od zachodu."
                });
                foreach (string skin in new[] { "dysp", "list" })
                {
                    SkinCatalog.Select(skin, false);
                    yield return null;
                    yield return null;
                    var sheet = view.Root.Q("payout").layout;
                    var details = view.Root.Q("lines").worldBound;
                    var profit = view.Root.Q<Label>("profit");
                    Assert.AreEqual("+214,15 zł", profit.text);
                    Assert.Greater(profit.resolvedStyle.fontSize, view.Root.Q("next-title").resolvedStyle.fontSize);
                    Assert.LessOrEqual(profit.worldBound.xMax, view.Root.Q("breakdown").worldBound.xMin);
                    Assert.AreEqual("Cofanie  ·  Naczepę ustawił placowy.", view.Root.Q<Label>("dock").text);
                    Assert.LessOrEqual(view.Root.Q("dock").worldBound.yMax, view.Root.Q("next").worldBound.yMin);
                    foreach (string key in new[] { "profit", "company", "next", "take" })
                        Assert.LessOrEqual(view.Root.Q(key).worldBound.yMax, details.yMin, key);
                    Assert.Greater(sheet.height, 0);
                    Assert.GreaterOrEqual(sheet.yMin, 0);
                    Assert.LessOrEqual(sheet.yMax * 720 / 1080, 660, "Keep the bottom 60 px for driving controls");
                }
            }
            finally { SkinCatalog.Select(original, false); }
        }

        [UnityTest]
        public IEnumerator PayoutReservesHudUntilDismissed()
        {
            string root = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
            var host = new GameObject("Payout test");
            try
            {
                var store = new CompanyProfile.Store(root, EconomySettings.Load(Path.Combine(root, "economy.json")));
                var company = store.Create("Test");
                var id = company.Ledger.Accept("job", 0m);
                Assert.AreEqual(DeliveryLedger.Result.Paid, company.Ledger.ConfirmUnload(id, 246m));
                var nav = host.AddComponent<NavigationService>();
                var follower = host.AddComponent<NavStreamFollower>();
                follower.nav = nav;
                follower.enabled = nav.enabled = false;
                var finale = host.AddComponent<CourseFinale>();
                finale.Initialize(follower, null);
                var receipt = DeliveryReceipt.Find(company.Ledger.Read(), id);
                finale.Show(company, receipt, null, "Opakowania zwrotne");
                Assert.IsTrue(nav.ShowingFinale);
                finale.Confirm();
                Assert.IsTrue(nav.ShowingFinale);
                yield return null;
                finale.Confirm();
                Assert.IsFalse(nav.ShowingFinale);
                finale.Show(company, receipt, null, "Opakowania zwrotne");
                finale.enabled = false;
                Assert.IsFalse(nav.ShowingFinale);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(host);
                if (Directory.Exists(root)) Directory.Delete(root, true);
            }
        }

        [TestCase("dysp")]
        [TestCase("list")]
        public void ConfirmLeavesReceiptUntilSeparateDismissal(string skin)
        {
            var original = SkinCatalog.Current.Info.id;
            try
            {
                SkinCatalog.Select(skin, false);
                Assert.AreEqual(skin, SkinCatalog.Current.Info.id);
                int calls = 0;
                using var view = new DeliveryReceiptView(() => calls++);
                var unload = view.Root.Q<Button>("unload");
                Assert.IsFalse(unload.enabledSelf);
                view.ShowReady();
                Submit(unload);
                Assert.AreEqual(1, calls);
                var id = Guid.NewGuid();
                // WORKING_VALUE synthetic receipt and profile balance after fuel.
                view.ShowPaid(id, 42.75m, 136.25m);
                Assert.IsFalse(unload.enabledSelf);
                var receipt = view.Root.Q<Label>("receipt");
                StringAssert.Contains(id.ToString("N"), receipt.text);
                StringAssert.Contains(136.25m.ToString("N2"), receipt.text);
                Assert.AreEqual(DisplayStyle.Flex, receipt.style.display.value);
                Submit(view.Root.Q<Button>("close-receipt"));
                Assert.AreEqual(DisplayStyle.None, receipt.style.display.value);
                Assert.AreEqual(1, calls);
            }
            finally { SkinCatalog.Select(original, false); }
        }

        static void Submit(Button button)
        {
            button.Focus();
            using var evt = NavigationSubmitEvent.GetPooled();
            evt.target = button;
            button.SendEvent(evt);
        }
    }
}
